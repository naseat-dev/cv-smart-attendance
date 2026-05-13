window.faceAttendance = (function () {

    let video = null;
    let canvas = null;
    let ctx = null;
    let stream = null;
    let timerId = null;
    let dotNetRef = null;
    let intervalMs = 600;
    let isProcessing = false;
    let isStarted = false;

    async function start(dotnetObjRef, fps = 2) {
        // Prevent double start
        if (isStarted) return;

        dotNetRef = dotnetObjRef;
        // Clamp FPS between 0.5 and 10 for safety
        const safeFps = Math.max(0.5, Math.min(10, fps || 2));
        intervalMs = Math.round(1000 / safeFps);

        video = document.getElementById("video");
        if (!video) {
            console.error("Video element with id 'video' not found.");
            return;
        }

        if (!canvas) {
            canvas = document.createElement("canvas");
            ctx = canvas.getContext("2d");
        }

        try {
            // Ask for a reasonable resolution to reduce bandwidth/CPU
            stream = await navigator.mediaDevices.getUserMedia({
                video: {
                    width: { ideal: 640 },
                    height: { ideal: 480 },
                    facingMode: "user"
                },
                audio: false
            });

            video.srcObject = stream;
            await video.play();

            isStarted = true;

            // Start capture loop
            timerId = setInterval(captureAndSend, intervalMs);

        } catch (err) {
            console.error("Camera failed:", err);
            alert("Cannot access camera: " + (err?.message || err));
            cleanup();
        }
    }

    function stop() {
        cleanup();
    }

    function cleanup() {
        if (timerId) {
            clearInterval(timerId);
            timerId = null;
        }

        if (stream) {
            try {
                stream.getTracks().forEach(t => t.stop());
            } catch (e) {
                console.warn("Error stopping stream tracks:", e);
            }
            stream = null;
        }

        if (video) {
            try {
                video.pause();
                video.srcObject = null;
            } catch (e) {
                console.warn("Error cleaning video element:", e);
            }
        }

        isProcessing = false;
        isStarted = false;
        dotNetRef = null;
    }

    async function captureAndSend() {
        if (!isStarted || !dotNetRef || !video || !ctx) return;

        // Skip if camera not ready yet
        if (video.readyState < 2) return;

        // Avoid overlapping calls if backend is slow
        if (isProcessing) return;
        isProcessing = true;

        try {
            const w = video.videoWidth;
            const h = video.videoHeight;

            if (!w || !h) {
                isProcessing = false;
                return;
            }

            canvas.width = w;
            canvas.height = h;

            ctx.drawImage(video, 0, 0, w, h);

            // Compress to JPEG and send as base64
            const dataUrl = canvas.toDataURL("image/jpeg", 0.8);
            const base64 = dataUrl.split(",")[1];

            await dotNetRef.invokeMethodAsync("ProcessFrame", base64);
        } catch (err) {
            console.error("Error in captureAndSend / .NET invoke:", err);
        } finally {
            isProcessing = false;
        }
    }

    window.addEventListener("beforeunload", () => {
        cleanup();
    });

    return { start, stop };

})();
