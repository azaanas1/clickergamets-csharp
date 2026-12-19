# Building & Running ClickerGameTS on Linux

**ClickerGameTS v2.3 (Codename: Circuit)** includes a native Linux port built with **Avalonia UI** and **.NET 10.0** inside the `ClickerGameTSLinux/` directory (available on the `linus` branch).

---

## Prerequisites

1. **.NET 10.0 SDK**
   * **Ubuntu 24.04+ / Debian 12+ :**
     ```bash
     sudo apt-get update && sudo apt-get install -y dotnet-sdk-10.0
     ```

2. **X11 / Font Desktop Libraries** *(required on minimal Linux installs or WSL)*
   ```bash
   sudo apt-get install -y libice6 libsm6 libx11-6 libxext6 libxrender1 libxtst6 libxi6 libfontconfig1
   ```

---

## Clone & Run from Source

1. **Clone the repository and switch to the `linus` branch:**
   ```bash
   git clone -b linus https://github.com/azaanas1/clickergamets-csharp.git
   cd clickergamets-csharp/ClickerGameTSLinux
   ```

2. **Restore dependencies and launch the game:**
   ```bash
   dotnet restore
   dotnet run
   ```

---

## Compile a Standalone Linux Executable

To build a single-file, self-contained binary that runs on any `linux-x64` machine without requiring the .NET runtime to be installed:

```bash
dotnet publish -c Release -r linux-x64 --self-contained true -p:PublishSingleFile=true -o ./publish-linux
chmod +x ./publish-linux/ClickerGameTSLinux
```

Run the compiled executable directly:

```bash
./publish-linux/ClickerGameTSLinux
```

*(For ARM64 Linux devices such as Raspberry Pi or ARM laptops, replace `-r linux-x64` with `-r linux-arm64`.)*

---

## Save File Location

Your game progress automatically saves in JSON format at:

```text
~/.local/share/CGTGames/ClickerGameTS/save-v2.3.json
```

You can also export or import `.json` save files anytime from **Settings** inside the game. And forget to mention you can get a pre-built from releases!
