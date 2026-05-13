# SmartAttendance – Face Recognition Attendance System

SmartAttendance is a Blazor Server application that uses real-time face recognition to automate school attendance.  
It detects a face, recognizes the student, records attendance, and can send Telegram notifications.

---

## 🚀 Features
- Real-time face detection (**Haar Cascade**)
- Face recognition using **MobileFaceNet (ONNX)**
- In-memory embedding database (fast matching)
- Automatic attendance check-in / check-out
- Telegram notification integration
- Azure Blob Storage for images & model files
- Classroom, student, and academic-year management
- Attendance dashboard and filtering

---
## 🛠️ Step 1 — Install .NET 10 SDK

SmartAttendance requires **.NET 10 SDK** (Preview) to run.

### 🔧 Install .NET 10 (Windows / macOS / Linux)

1. Go to the official download page:  
   https://dotnet.microsoft.com/en-us/download/dotnet/10.0

2. Download the installer for your operating system:
   - **Windows x64 Installer**
   - **macOS Installer**
   - **Linux Package or Tarball**

3. Run the installer and follow the setup steps.

4. Verify installation:
   ```bash
   dotnet --version
you could see 
   10.x.x
   
## 📁 Project Structure
SmartAttendance/
- SmartAttendance.Application
- SmartAttendance.Infrastructure
- SmartAttendance.Portal

## ▶️ How to Run the Project

You can run SmartAttendance in two ways:  
1) Using **Visual Studio**, or  
2) Using the **command line**.

---

### ✅ Option 1 — Run Using Visual Studio

1. Open the solution file:
2. In Solution Explorer, right-click:
→ choose **"Set as Startup Project"**
   SmartAttendance.Portal
3. Update the PostgreSQL connection string in:
   ```
    "ConnectionStrings": {
      "DefaultConnection": "Host=localhost;Port=5432;Database=smartattendance;Username=postgres;Password=your_password",
       "AzureBlobStorage":""
    }

4. Press **F5** to run debug or **Ctrl + F5** to run without debug.

The application will start at:

---

### ✅ Option 2 — Run Using Command Line

1. Navigate to the Portal project:
   ```bash
   cd SmartAttendance/SmartAttendance.Portal
   dotnet restore
   dotnet run
Update the PostgreSQL connection string in:   
SmartAttendance.Infrastructure/appsettings.Development.json

