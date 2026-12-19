# ClickerGameTS

A C# WPF clicker game built on .NET 10. THIS ONLY WORKS ON WINDOWS 10 AND 11!

To run on Linux, check out the branch **linus**

---

## 🎮 How to Play (Choose One Option)

### Option 1: Download Prebuilt Installer (Recommended for Players)
No coding tools or .NET runtime installation required.

1. Go to the **[Releases](../../releases)** page on GitHub.
2. Download the latest **`ClickerGameTS_Setup.exe`**.
3. Run the installer and follow the on-screen instructions to launch the game.

---

### Option 2: Build from Source (For Developers)
If you want to inspect the code or compile the game yourself using the `.slnx` solution file:

#### Prerequisites
* .NET 10 SDK (or Visual Studio 2022 17.13+ / VS Code with C# Dev Kit)
* Windows 10 / 11 (x64)

#### Steps
1. **Clone the repository:**
   ```bash
   git clone https://github.com/azaanas1/clickergamets_csharp
   cd ClickerGameTS_CSHARP
   ```

2. **Build and run using the `.slnx` solution:**
   ```bash
   dotnet build ClickerGameTS_CSHARP.slnx -c Release
   dotnet run --project ClickerGameTS/ClickerGameTS.csproj -c Release
   ```
   *(Alternatively, double-click **`ClickerGameTS_CSHARP.slnx`** to open and run it in Visual Studio or VS Code.)*
