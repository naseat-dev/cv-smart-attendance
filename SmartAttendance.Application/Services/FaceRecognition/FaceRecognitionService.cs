using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OpenCvSharp;
using OpenCvSharp.Dnn;
using OpenCvSharp.ML;
using SmartAttendance.Infrastructure.Models;
using System.Collections.Concurrent;
using Point = OpenCvSharp.Point;
using Size = OpenCvSharp.Size;

namespace SmartAttendance.Application.Services.FaceRecognition;

public class FaceRecognitionService : IDisposable
{
    private readonly BlobServiceClient? _blobService;
    private readonly bool _useCloudStorage;
    private readonly string _modelsContainer;
    private readonly string _datasetContainer;
    private readonly string _modelsLocalDir;
    private readonly string _datasetLocalDir;
    private readonly RecognitionEngine _engine;
    private readonly IServiceScopeFactory _scopeFactory;

    private CascadeClassifier? _faceCascade;
    private Net? _faceDnn;
    private CLAHE? _clahe;
    private SVM? _svm;
    private Mat? _pcaMean;
    private Mat? _pcaEigenVectors;

    private readonly Size _faceSize = new(112, 112);
    private readonly object _modelLock = new();
    private readonly SemaphoreSlim _refreshLock = new(1, 1);
    private readonly object _scoreLock = new();

    private readonly ConcurrentDictionary<int, List<float[]>> _embeddingDb = new();
    private readonly ConcurrentDictionary<int, string> _studentLabels = new();
    private readonly Dictionary<int, string> _labelToName = new();
    private readonly List<TrainingVector> _projectedTrainVectors = new();

    private readonly Queue<double> _recentScores = new();
    private double _scoreSum;
    private double _matchDistanceThreshold = 0.90;

    private const int FrameWindow = 5;
    private const int MinFramesForDecision = 3;
    private const double MobileSimilarityThreshold = 0.70;
    private const double MobileAverageThreshold = 0.65;
    private const double PcaAverageThreshold = 0.50;
    private const int MaxPcaComponents = 64;

    public int LoadedStudentCount { get; private set; }
    public int LoadedEmbeddingCount { get; private set; }
    public Task? InitializeTask => _initializeTask;
    public bool IsInitialized => _initialized;
    public bool HasTrainedModel => _hasTrainedModel;
    public string LastTrainingStatus => _lastTrainingStatus;
    public string EngineName => _engine == RecognitionEngine.MobileFaceNet ? "MobileFaceNet" : "PCA+SVM";

    private Task? _initializeTask;
    private bool _initialized;
    private bool _hasTrainedModel;
    private string _lastTrainingStatus = "Not trained.";

    public FaceRecognitionService(
        BlobServiceClient? blobService,
        string modelsContainer,
        string datasetContainer,
        string modelsLocalDir,
        string datasetLocalDir,
        bool useCloudStorage,
        string recognitionEngine,
        IServiceScopeFactory scopeFactory)
    {
        if (useCloudStorage && blobService == null)
            throw new ArgumentNullException(nameof(blobService), "BlobServiceClient is required in cloud mode.");

        _blobService = blobService;
        _modelsContainer = modelsContainer;
        _datasetContainer = datasetContainer;
        _modelsLocalDir = modelsLocalDir;
        _datasetLocalDir = datasetLocalDir;
        _useCloudStorage = useCloudStorage;
        _engine = ParseEngine(recognitionEngine);
        _scopeFactory = scopeFactory ?? throw new ArgumentNullException(nameof(scopeFactory));

        Directory.CreateDirectory(_modelsLocalDir);
        Directory.CreateDirectory(_datasetLocalDir);

        _initializeTask = InitializeAsync();
    }

    private async Task InitializeAsync()
    {
        try
        {
            await DownloadModelIfMissingAsync("haarcascade_frontalface_default.xml");
            if (_engine == RecognitionEngine.MobileFaceNet)
                await DownloadModelIfMissingAsync("mobilefacenet.onnx");

            var cascadePath = Path.Combine(_modelsLocalDir, "haarcascade_frontalface_default.xml");
            if (File.Exists(cascadePath))
                _faceCascade = new CascadeClassifier(cascadePath);

            if (_faceCascade == null)
                throw new InvalidOperationException("Face detector model not found: haarcascade_frontalface_default.xml");

            var dnnPath = Path.Combine(_modelsLocalDir, "mobilefacenet.onnx");
            if (File.Exists(dnnPath))
                _faceDnn = CvDnn.ReadNet(dnnPath);

            if (_engine == RecognitionEngine.MobileFaceNet && _faceDnn == null)
                throw new InvalidOperationException("MobileFaceNet model not found: mobilefacenet.onnx");

            _clahe = Cv2.CreateCLAHE(clipLimit: 1.8, tileGridSize: new Size(8, 8));

            await RefreshModelAsync();
            _initialized = true;
        }
        catch (Exception ex)
        {
            _initialized = false;
            _hasTrainedModel = false;
            _lastTrainingStatus = $"Initialization failed: {ex.Message}";
            throw;
        }
    }

    public async Task RefreshModelAsync(CancellationToken cancellationToken = default)
    {
        await _refreshLock.WaitAsync(cancellationToken);
        try
        {
            if (_engine == RecognitionEngine.MobileFaceNet)
            {
                await LoadEmbeddingsFromDatabaseAsync(cancellationToken);
            }
            else
            {
                await DownloadDatasetAsync(cancellationToken);
                TrainPcaSvmFromDataset();
            }
        }
        finally
        {
            _refreshLock.Release();
        }
    }

    public async Task<(int Students, int Embeddings)> ReloadEmbeddingsAsync()
    {
        if (InitializeTask is not null)
            await InitializeTask;

        await RefreshModelAsync();
        return (LoadedStudentCount, LoadedEmbeddingCount);
    }

    private async Task DownloadModelIfMissingAsync(string fileName)
    {
        var localPath = Path.Combine(_modelsLocalDir, fileName);
        if (File.Exists(localPath)) return;
        if (!_useCloudStorage || _blobService == null) return;

        var container = _blobService.GetBlobContainerClient(_modelsContainer);
        var blob = container.GetBlobClient(fileName);
        if (await blob.ExistsAsync().ConfigureAwait(false))
            await blob.DownloadToAsync(localPath).ConfigureAwait(false);
    }

    private async Task DownloadDatasetAsync(CancellationToken cancellationToken)
    {
        if (!_useCloudStorage || _blobService == null) return;

        var container = _blobService.GetBlobContainerClient(_datasetContainer);
        if (!await container.ExistsAsync(cancellationToken).ConfigureAwait(false)) return;

        await foreach (BlobItem blobItem in container.GetBlobsAsync(prefix: null, cancellationToken: cancellationToken))
        {
            var localPath = Path.Combine(_datasetLocalDir, blobItem.Name.Replace('/', Path.DirectorySeparatorChar));
            var localDir = Path.GetDirectoryName(localPath);
            if (localDir == null) continue;

            Directory.CreateDirectory(localDir);
            if (File.Exists(localPath)) continue;

            var blobClient = container.GetBlobClient(blobItem.Name);
            await blobClient.DownloadToAsync(localPath, cancellationToken).ConfigureAwait(false);
        }
    }

    private async Task LoadEmbeddingsFromDatabaseAsync(CancellationToken cancellationToken)
    {
        if (_faceDnn == null)
        {
            _hasTrainedModel = false;
            LoadedStudentCount = 0;
            LoadedEmbeddingCount = 0;
            _lastTrainingStatus = "MobileFaceNet preparation skipped: ONNX model not loaded.";
            return;
        }

        try
        {
            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var all = await db.FaceEmbeddings
                .Include(e => e.Student)
                .AsNoTracking()
                .ToListAsync(cancellationToken);

            _embeddingDb.Clear();
            _studentLabels.Clear();

            foreach (var item in all)
            {
                if (item.Embedding is not { Length: > 0 })
                    continue;

                var vec = item.Embedding.ToArray();
                NormalizeL2InPlace(vec);

                var list = _embeddingDb.GetOrAdd(item.StudentId, _ => new List<float[]>());
                list.Add(vec);

                if (!_studentLabels.ContainsKey(item.StudentId))
                {
                    var label = !string.IsNullOrWhiteSpace(item.Student.Code)
                        ? item.Student.Code
                        : $"{item.Student.FirstName} {item.Student.LastName}".Trim();
                    _studentLabels[item.StudentId] = label;
                }
            }

            LoadedStudentCount = _embeddingDb.Count;
            LoadedEmbeddingCount = _embeddingDb.Values.Sum(v => v.Count);
            _hasTrainedModel = LoadedEmbeddingCount > 0;
            _lastTrainingStatus = _hasTrainedModel
                ? $"MobileFaceNet ready with {LoadedEmbeddingCount} embeddings, {LoadedStudentCount} classes."
                : "MobileFaceNet preparation skipped: no embeddings found in database.";
        }
        catch (Exception ex)
        {
            _hasTrainedModel = false;
            LoadedStudentCount = 0;
            LoadedEmbeddingCount = 0;
            _lastTrainingStatus = $"MobileFaceNet loading failed: {ex.Message}";
        }
    }

    private void TrainPcaSvmFromDataset()
    {
        if (_faceCascade == null || !Directory.Exists(_datasetLocalDir))
        {
            _hasTrainedModel = false;
            LoadedStudentCount = 0;
            LoadedEmbeddingCount = 0;
            _lastTrainingStatus = "PCA+SVM training skipped: detector or dataset folder not ready.";
            return;
        }

        var faceVectors = new List<float[]>();
        var labels = new List<int>();
        var labelToName = new Dictionary<int, string>();
        var nameToLabel = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var nextLabel = 0;

        foreach (var personDir in Directory.GetDirectories(_datasetLocalDir))
        {
            var dirName = Path.GetFileName(personDir);
            if (!nameToLabel.TryGetValue(dirName, out var label))
            {
                label = nextLabel++;
                nameToLabel[dirName] = label;
                labelToName[label] = GetDisplayNameFromDirectory(dirName);
            }

            foreach (var file in Directory.GetFiles(personDir))
            {
                using var src = Cv2.ImRead(file, ImreadModes.Color);
                if (src.Empty()) continue;
                if (!TryExtractFaceVector(src, out var vector)) continue;
                faceVectors.Add(vector);
                labels.Add(label);
            }
        }

        LoadedStudentCount = labelToName.Count;
        LoadedEmbeddingCount = faceVectors.Count;

        if (faceVectors.Count < 4 || labelToName.Count < 2)
        {
            _hasTrainedModel = false;
            _lastTrainingStatus = "PCA+SVM training skipped: need at least 4 samples and 2 labels.";
            return;
        }

        var sampleCount = faceVectors.Count;
        var featureLength = faceVectors[0].Length;
        var componentCount = Math.Min(MaxPcaComponents, Math.Min(sampleCount - 1, featureLength));
        if (componentCount < 2)
        {
            _hasTrainedModel = false;
            _lastTrainingStatus = "PCA+SVM training skipped: not enough PCA components.";
            return;
        }

        var trainRaw = BuildFeatureMatrix(faceVectors, featureLength);
        using var trainRawMat = new Mat(sampleCount, featureLength, MatType.CV_32FC1);
        trainRawMat.SetArray(trainRaw);

        var mean = new Mat();
        var eigenVectors = new Mat();
        Cv2.PCACompute(trainRawMat, mean, eigenVectors, componentCount);

        using var projected = new Mat();
        Cv2.PCAProject(trainRawMat, mean, eigenVectors, projected);

        var projectedTrainVectors = new List<TrainingVector>(sampleCount);
        var projectedArray = new float[sampleCount * componentCount];
        for (var rowIndex = 0; rowIndex < sampleCount; rowIndex++)
        {
            using var row = projected.Row(rowIndex);
            row.GetArray(out float[] rowValues);
            NormalizeL2InPlace(rowValues);

            for (var col = 0; col < componentCount; col++)
                projectedArray[(rowIndex * componentCount) + col] = rowValues[col];

            projectedTrainVectors.Add(new TrainingVector(labels[rowIndex], rowValues));
        }

        using var trainProjectedMat = new Mat(sampleCount, componentCount, MatType.CV_32FC1);
        trainProjectedMat.SetArray(projectedArray);

        using var labelsMat = new Mat(sampleCount, 1, MatType.CV_32SC1);
        labelsMat.SetArray(labels.ToArray());

        var svm = SVM.Create();
        svm.Type = SVM.Types.CSvc;
        svm.KernelType = SVM.KernelTypes.Linear;
        svm.C = 2.0;
        svm.TermCriteria = new TermCriteria(CriteriaTypes.MaxIter | CriteriaTypes.Eps, 2000, 1e-6);

        var trained = svm.Train(trainProjectedMat, SampleTypes.RowSample, labelsMat);
        if (!trained)
        {
            svm.Dispose();
            mean.Dispose();
            eigenVectors.Dispose();
            _hasTrainedModel = false;
            _lastTrainingStatus = "PCA+SVM training failed.";
            return;
        }

        var adaptiveThreshold = ComputeAdaptiveDistanceThreshold(projectedTrainVectors);

        lock (_modelLock)
        {
            _svm?.Dispose();
            _pcaMean?.Dispose();
            _pcaEigenVectors?.Dispose();

            _svm = svm;
            _pcaMean = mean;
            _pcaEigenVectors = eigenVectors;

            _labelToName.Clear();
            foreach (var kvp in labelToName)
                _labelToName[kvp.Key] = kvp.Value;

            _projectedTrainVectors.Clear();
            _projectedTrainVectors.AddRange(projectedTrainVectors);
            _matchDistanceThreshold = adaptiveThreshold;
            _hasTrainedModel = true;
        }

        _lastTrainingStatus = $"PCA+SVM trained with {sampleCount} samples, {labelToName.Count} classes, {_matchDistanceThreshold:0.000} distance threshold.";
    }

    public float[]? GetEmbeddingFromBytes(byte[] imageBytes)
    {
        if (!IsInitialized || _faceCascade == null || _faceDnn == null) return null;

        using var mat = Cv2.ImDecode(imageBytes, ImreadModes.Color);
        if (mat.Empty()) return null;

        if (!TryDetectLargestFace(mat, out var faceRect)) return null;
        using var faceRoi = new Mat(mat, faceRect).Clone();
        return GetMobileFaceEmbeddingFromRoi(faceRoi);
    }

    public void UpdateStudentEmbeddings(int studentId, string label, IEnumerable<float[]> embeddings)
    {
        if (_engine != RecognitionEngine.MobileFaceNet || studentId <= 0)
            return;

        var normalized = new List<float[]>();
        foreach (var emb in embeddings)
        {
            if (emb is not { Length: > 0 }) continue;
            var copy = emb.ToArray();
            NormalizeL2InPlace(copy);
            normalized.Add(copy);
        }

        if (normalized.Count == 0)
            return;

        _embeddingDb[studentId] = normalized;
        _studentLabels[studentId] = label;

        LoadedStudentCount = _embeddingDb.Count;
        LoadedEmbeddingCount = _embeddingDb.Values.Sum(v => v.Count);
        _hasTrainedModel = LoadedEmbeddingCount > 0;
        ResetRollingScore();
    }

    public RecognitionResult RecognizeFromImageBytes(byte[] imageBytes)
    {
        if (!IsInitialized || _faceCascade == null)
            return new RecognitionResult { Matched = false, LabelName = "NotInitialized" };

        using var src = Cv2.ImDecode(imageBytes, ImreadModes.Color);
        if (src.Empty())
            return new RecognitionResult { Matched = false, LabelName = "Unknown" };

        if (!TryDetectLargestFace(src, out var faceRect))
        {
            ResetRollingScore();
            return new RecognitionResult { Matched = false, LabelName = "Unknown" };
        }

        using var faceRoiColor = new Mat(src, faceRect).Clone();
        var prediction = _engine == RecognitionEngine.MobileFaceNet
            ? PredictWithMobileFaceNet(faceRoiColor)
            : PredictWithPca(faceRoiColor);

        double avgScore;
        int windowCount;
        lock (_scoreLock)
        {
            _recentScores.Enqueue(prediction.Confidence);
            _scoreSum += prediction.Confidence;

            while (_recentScores.Count > FrameWindow)
                _scoreSum -= _recentScores.Dequeue();

            windowCount = _recentScores.Count;
            avgScore = windowCount > 0 ? _scoreSum / windowCount : 0.0;
        }

        var requiredAverage = _engine == RecognitionEngine.MobileFaceNet ? MobileAverageThreshold : PcaAverageThreshold;
        var matched = prediction.MatchedByThreshold && windowCount >= MinFramesForDecision && avgScore >= requiredAverage;
        var labelName = matched ? prediction.LabelName : "Unknown";

        Cv2.Rectangle(src, faceRect, matched ? Scalar.Green : Scalar.Red, 2);
        Cv2.PutText(
            src,
            $"{labelName} ({avgScore:0.00})",
            new Point(faceRect.X, Math.Max(faceRect.Y - 5, 12)),
            HersheyFonts.HersheySimplex,
            0.7,
            Scalar.Yellow,
            2);

        return new RecognitionResult
        {
            Matched = matched,
            LabelName = labelName,
            Confidence = prediction.Confidence,
            AnnotatedImageJpeg = src.ImEncode(".jpg")
        };
    }

    private PredictionResult PredictWithMobileFaceNet(Mat faceRoiColor)
    {
        if (_faceDnn == null || _embeddingDb.IsEmpty)
            return PredictionResult.Unknown;

        var embedding = GetMobileFaceEmbeddingFromRoi(faceRoiColor);
        if (embedding == null)
            return PredictionResult.Unknown;

        var bestSimilarity = -1.0;
        var matchedStudentId = 0;

        foreach (var kvp in _embeddingDb)
        {
            foreach (var stored in kvp.Value)
            {
                double sim;
                try
                {
                    sim = DotProduct(embedding, stored);
                }
                catch (ArgumentException)
                {
                    sim = CosineSimilarity(embedding, stored);
                }

                if (sim > bestSimilarity)
                {
                    bestSimilarity = sim;
                    matchedStudentId = kvp.Key;
                }
            }
        }

        if (bestSimilarity < -1.0 || matchedStudentId == 0)
            return PredictionResult.Unknown;

        if (!_studentLabels.TryGetValue(matchedStudentId, out var labelName))
            labelName = matchedStudentId.ToString();

        return new PredictionResult
        {
            LabelName = labelName,
            Confidence = SimilarityToConfidence(bestSimilarity),
            MatchedByThreshold = bestSimilarity >= MobileSimilarityThreshold
        };
    }

    private PredictionResult PredictWithPca(Mat faceRoiColor)
    {
        var rawFaceVector = BuildFaceVectorFromRoi(faceRoiColor);
        if (rawFaceVector == null)
            return PredictionResult.Unknown;

        lock (_modelLock)
        {
            if (_svm == null || _pcaMean == null || _pcaEigenVectors == null || _projectedTrainVectors.Count == 0)
                return PredictionResult.Unknown;

            using var sampleMat = new Mat(1, rawFaceVector.Length, MatType.CV_32FC1);
            sampleMat.SetArray(rawFaceVector);

            using var projected = new Mat();
            Cv2.PCAProject(sampleMat, _pcaMean, _pcaEigenVectors, projected);
            projected.GetArray(out float[] projectedVector);
            NormalizeL2InPlace(projectedVector);

            var predictedLabelRaw = _svm.Predict(projected);
            var predictedLabel = Convert.ToInt32(Math.Round(predictedLabelRaw));
            if (!_labelToName.TryGetValue(predictedLabel, out var labelName))
                return PredictionResult.Unknown;

            var nearestDistance = FindNearestDistanceInClass(predictedLabel, projectedVector);
            if (double.IsInfinity(nearestDistance))
                return PredictionResult.Unknown;

            var matchedByThreshold = nearestDistance <= _matchDistanceThreshold;
            var confidence = DistanceToConfidence(nearestDistance, _matchDistanceThreshold);

            return new PredictionResult
            {
                LabelName = labelName,
                Confidence = confidence,
                MatchedByThreshold = matchedByThreshold
            };
        }
    }

    private bool TryDetectLargestFace(Mat colorFrame, out Rect faceRect)
    {
        faceRect = default;
        if (_faceCascade == null) return false;

        using var gray = new Mat();
        Cv2.CvtColor(colorFrame, gray, ColorConversionCodes.BGR2GRAY);
        EnhanceGrayForDetection(gray);

        var faces = _faceCascade.DetectMultiScale(
            gray,
            1.1,
            4,
            HaarDetectionTypes.ScaleImage,
            minSize: new Size(60, 60));

        if (faces.Length == 0) return false;

        faceRect = faces.OrderByDescending(f => f.Width * f.Height).First();
        return true;
    }

    private bool TryExtractFaceVector(Mat colorImage, out float[] vector)
    {
        vector = Array.Empty<float>();
        if (!TryDetectLargestFace(colorImage, out var faceRect))
            return false;

        using var faceRoiColor = new Mat(colorImage, faceRect).Clone();
        var extracted = BuildFaceVectorFromRoi(faceRoiColor);
        if (extracted == null) return false;

        vector = extracted;
        return true;
    }

    private float[]? BuildFaceVectorFromRoi(Mat faceRoiColor)
    {
        if (faceRoiColor.Empty()) return null;

        TryMildGammaIfVeryDark(faceRoiColor);

        using var grayFace = new Mat();
        Cv2.CvtColor(faceRoiColor, grayFace, ColorConversionCodes.BGR2GRAY);
        EnhanceGrayForDetection(grayFace);

        using var resized = new Mat();
        Cv2.Resize(grayFace, resized, _faceSize);

        using var floatFace = new Mat();
        resized.ConvertTo(floatFace, MatType.CV_32FC1, 1.0 / 255.0);

        using var rowVector = floatFace.Reshape(1, 1);
        rowVector.GetArray(out float[] vector);
        return vector;
    }

    private float[]? GetMobileFaceEmbeddingFromRoi(Mat faceRoiColor)
    {
        if (_faceDnn == null || faceRoiColor.Empty()) return null;

        using var preparedFace = PrepareFaceForMobileFaceNet(faceRoiColor);
        using var blob = CvDnn.BlobFromImage(
            preparedFace,
            1.0 / 128.0,
            _faceSize,
            new Scalar(127.5, 127.5, 127.5),
            swapRB: true,
            crop: false);

        _faceDnn.SetInput(blob);
        using var output = _faceDnn.Forward();
        using var flatOutput = output.Reshape(1, 1);
        if (!flatOutput.GetArray(out float[] embedding))
            return null;

        NormalizeL2InPlace(embedding);
        return embedding;
    }

    private Mat PrepareFaceForMobileFaceNet(Mat faceRoiColor)
    {
        var src = faceRoiColor.Clone();
        var prepared = new Mat();

        TryMildGammaIfVeryDark(src);
        Cv2.Resize(src, prepared, _faceSize);
        src.Dispose();

        return prepared;
    }

    private static float[] BuildFeatureMatrix(IReadOnlyList<float[]> vectors, int featureLength)
    {
        var matrix = new float[vectors.Count * featureLength];
        for (var row = 0; row < vectors.Count; row++)
        {
            var vector = vectors[row];
            for (var col = 0; col < featureLength; col++)
                matrix[(row * featureLength) + col] = vector[col];
        }

        return matrix;
    }

    private static double ComputeAdaptiveDistanceThreshold(IReadOnlyList<TrainingVector> trainVectors)
    {
        var nearestDistances = new List<double>();
        for (var i = 0; i < trainVectors.Count; i++)
        {
            var current = trainVectors[i];
            var best = double.PositiveInfinity;

            for (var j = 0; j < trainVectors.Count; j++)
            {
                if (i == j) continue;
                var other = trainVectors[j];
                if (other.Label != current.Label) continue;

                var dist = EuclideanDistance(current.Vector, other.Vector);
                if (dist < best) best = dist;
            }

            if (!double.IsInfinity(best))
                nearestDistances.Add(best);
        }

        if (nearestDistances.Count == 0) return 0.90;

        var mean = nearestDistances.Average();
        var variance = nearestDistances.Select(d => (d - mean) * (d - mean)).Average();
        var std = Math.Sqrt(variance);
        var threshold = mean + (2.0 * std);
        return Math.Clamp(threshold, 0.35, 1.25);
    }

    private double FindNearestDistanceInClass(int label, IReadOnlyList<float> projectedVector)
    {
        var best = double.PositiveInfinity;
        foreach (var sample in _projectedTrainVectors)
        {
            if (sample.Label != label) continue;
            var dist = EuclideanDistance(projectedVector, sample.Vector);
            if (dist < best) best = dist;
        }

        return best;
    }

    private void ResetRollingScore()
    {
        lock (_scoreLock)
        {
            _recentScores.Clear();
            _scoreSum = 0;
        }
    }

    private void EnhanceGrayForDetection(Mat gray)
    {
        if (gray.Empty() || _clahe == null) return;
        _clahe.Apply(gray, gray);
    }

    private static void TryMildGammaIfVeryDark(Mat face)
    {
        using var gray = new Mat();
        Cv2.CvtColor(face, gray, ColorConversionCodes.BGR2GRAY);
        var mean = Cv2.Mean(gray).Val0;
        if (mean >= 50) return;

        using var floatMat = new Mat();
        face.ConvertTo(floatMat, MatType.CV_32FC3, 1.0 / 255.0);
        Cv2.Pow(floatMat, 1.15, floatMat);
        floatMat.ConvertTo(face, MatType.CV_8UC3, 255.0);
    }

    private static void NormalizeL2InPlace(float[] vector)
    {
        double sumSquares = 0;
        for (var i = 0; i < vector.Length; i++)
            sumSquares += vector[i] * vector[i];

        var norm = Math.Sqrt(sumSquares);
        if (norm <= 0) return;

        var inv = 1.0 / norm;
        for (var i = 0; i < vector.Length; i++)
            vector[i] = (float)(vector[i] * inv);
    }

    private static double EuclideanDistance(IReadOnlyList<float> a, IReadOnlyList<float> b)
    {
        if (a.Count != b.Count)
            throw new ArgumentException("Vectors must have the same dimensions.");

        var sum = 0.0;
        for (var i = 0; i < a.Count; i++)
        {
            var d = a[i] - b[i];
            sum += d * d;
        }

        return Math.Sqrt(sum);
    }

    private static double DotProduct(IReadOnlyList<float> a, IReadOnlyList<float> b)
    {
        if (a.Count != b.Count)
            throw new ArgumentException("Vectors must have the same dimensions.");

        var dot = 0.0;
        for (var i = 0; i < a.Count; i++)
            dot += (double)a[i] * b[i];

        return dot;
    }

    private static double CosineSimilarity(IReadOnlyList<float> a, IReadOnlyList<float> b)
    {
        if (a.Count != b.Count)
            throw new ArgumentException("Vectors must have the same dimensions.");

        var dot = 0.0;
        var magA = 0.0;
        var magB = 0.0;
        for (var i = 0; i < a.Count; i++)
        {
            dot += (double)a[i] * b[i];
            magA += a[i] * a[i];
            magB += b[i] * b[i];
        }

        var denom = Math.Sqrt(magA) * Math.Sqrt(magB);
        return denom > 0 ? dot / denom : 0.0;
    }

    private static double DistanceToConfidence(double distance, double threshold)
    {
        var safeThreshold = Math.Max(threshold, 1e-6);
        var ratio = Math.Max(distance, 0.0) / safeThreshold;
        var confidence = 1.0 / (1.0 + ratio);
        return Math.Clamp(confidence, 0.0, 1.0);
    }

    private static double SimilarityToConfidence(double similarity)
    {
        return Math.Clamp((similarity + 1.0) / 2.0, 0.0, 1.0);
    }

    private static string GetDisplayNameFromDirectory(string directoryName)
    {
        var dashIndex = directoryName.LastIndexOf('-');
        return dashIndex > 0 ? directoryName[..dashIndex] : directoryName;
    }

    private static RecognitionEngine ParseEngine(string? value)
    {
        var engine = value?.Trim().ToLowerInvariant();
        return engine switch
        {
            "mobilefacenet" or "mobile" or "facenet" => RecognitionEngine.MobileFaceNet,
            _ => RecognitionEngine.PcaSvm
        };
    }

    public void Dispose()
    {
        _faceCascade?.Dispose();
        _faceDnn?.Dispose();
        _clahe?.Dispose();
        _svm?.Dispose();
        _pcaMean?.Dispose();
        _pcaEigenVectors?.Dispose();
        _refreshLock.Dispose();
    }
}

public class RecognitionResult
{
    public bool Matched { get; set; }
    public string LabelName { get; set; } = "";
    public double Confidence { get; set; }
    public byte[]? AnnotatedImageJpeg { get; set; }
}

internal sealed record TrainingVector(int Label, float[] Vector);

internal sealed class PredictionResult
{
    public static PredictionResult Unknown => new()
    {
        LabelName = "Unknown",
        Confidence = 0.0,
        MatchedByThreshold = false
    };

    public string LabelName { get; set; } = "Unknown";
    public double Confidence { get; set; }
    public bool MatchedByThreshold { get; set; }
}

internal enum RecognitionEngine
{
    PcaSvm = 0,
    MobileFaceNet = 1
}
