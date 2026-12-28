using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using Debug = UnityEngine.Debug;

// After every Web build that succeeds: makes a new ZIP for itch.io beside it, with the date and time in its
// name, and shows it in its folder. Unity itself only overwrites the files of the last build.
// The files inside are not compressed with Brotli or gzip, because the game then needs special server headers.
// If the ZIP fails, the build is still good: the Console says why.
public sealed class WebBuildZip : IPostprocessBuildWithReport
{
    private const string MenuPath = "Tools/Block Armada/Make itch.io ZIP From Last Web Build";
    private const string LastBuildKey = "OrcaTetris.WebBuildZip.LastBuild";

    // Last, so that everything else has written its files.
    public int callbackOrder => int.MaxValue;

    public void OnPostprocessBuild(BuildReport report)
    {
        if (report.summary.platform != BuildTarget.WebGL) return;
        string build = Path.GetFullPath(report.summary.outputPath);
        EditorUserSettings.SetConfigValue(LastBuildKey, build);
        MakeAndShow(build);
    }

    [MenuItem(MenuPath, false, 40)]
    private static void MakeFromLast()
    {
        string build = EditorUserSettings.GetConfigValue(LastBuildKey);
        if (string.IsNullOrEmpty(build) || !File.Exists(Path.Combine(build, "index.html")))
        {
            Debug.LogError("[WebBuildZip] No Web build found. Build for Web first.");
            return;
        }
        MakeAndShow(build);
    }

    private static void MakeAndShow(string build)
    {
        try
        {
            string zip = Make(build);
            Debug.Log("[WebBuildZip] Upload this file to itch.io: " + zip);
            if (!Application.isBatchMode) EditorUtility.RevealInFinder(zip);
        }
        catch (Exception e)
        {
            Debug.LogError("[WebBuildZip] The build is fine, but its ZIP was not made: " + e);
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }
    }

    private static string Make(string build)
    {
        string page = File.ReadAllText(Path.Combine(build, "index.html"));
        string zip = FreeName(build);
        string part = zip + ".part";
        string temp = FileUtil.GetUniqueTempPathInProject();
        Directory.CreateDirectory(temp);
        try
        {
            using (var file = new FileStream(part, FileMode.Create))
            using (var archive = new ZipArchive(file, ZipArchiveMode.Create))
            {
                // Only the files that the page asks for: old builds and APKs in the same folder stay out.
                foreach (string path in Directory.GetFiles(Path.Combine(build, "Build")))
                {
                    string name = Path.GetFileName(path);
                    if (!page.Contains("/" + name + "\"")) continue;
                    if (!Application.isBatchMode) EditorUtility.DisplayProgressBar("itch.io ZIP", name, 0.5f);

                    string plain = Unpack(path, temp);
                    string plainName = Path.GetFileName(plain);
                    page = page.Replace("/" + name + "\"", "/" + plainName + "\"");
                    Add(archive, plain, "Build/" + plainName);
                }
                if (Regex.IsMatch(page, "\\.(br|gz)\""))
                    throw new IOException("index.html still asks for a compressed file.");

                AddFolder(archive, build, "TemplateData");
                AddFolder(archive, build, "StreamingAssets");
                using (var writer = new StreamWriter(archive.CreateEntry("index.html").Open()))
                    writer.Write(page);
            }
            File.Move(part, zip);
            return zip;
        }
        finally
        {
            if (File.Exists(part)) File.Delete(part);
            Directory.Delete(temp, true);
        }
    }

    private static string FreeName(string build)
    {
        string name = Path.Combine(build, "orcatetris-itch-" + DateTime.Now.ToString("yyyy-MM-dd-HHmm",
            System.Globalization.CultureInfo.InvariantCulture));
        string zip = name + ".zip";
        for (int i = 2; File.Exists(zip); i++) zip = name + "-" + i + ".zip";
        return zip;
    }

    // The path of the file as it was before Unity compressed it.
    private static string Unpack(string path, string temp)
    {
        string ending = Path.GetExtension(path);
        if (ending != ".br" && ending != ".gz") return path;

        string plain = Path.Combine(Path.GetFullPath(temp), Path.GetFileNameWithoutExtension(path));
        if (ending == ".gz")
        {
            using (var from = new GZipStream(File.OpenRead(path), CompressionMode.Decompress))
            using (var to = File.Create(plain))
                from.CopyTo(to);
            return plain;
        }

        // Unity's own Brotli program, the one that compressed the file.
        string tools = Path.Combine(BuildPipeline.GetPlaybackEngineDirectory(BuildTarget.WebGL, BuildOptions.None), "BuildTools", "Brotli");
        string program = Application.platform == RuntimePlatform.WindowsEditor
            ? Path.Combine(tools, "win_x86_64", "brotli.exe")
            : Path.Combine(tools, "macos", "brotli");
        var start = new ProcessStartInfo(program, $"--decompress --force --input \"{path}\" --output \"{plain}\"")
        {
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        using (var process = Process.Start(start))
        {
            process.WaitForExit();
            if (process.ExitCode != 0 || !File.Exists(plain))
                throw new IOException("Could not unpack " + Path.GetFileName(path) + " (code " + process.ExitCode + ").");
        }
        return plain;
    }

    private static void AddFolder(ZipArchive archive, string build, string folder)
    {
        string root = Path.Combine(build, folder);
        if (!Directory.Exists(root)) return;
        foreach (string path in Directory.GetFiles(root, "*", SearchOption.AllDirectories))
        {
            // Firebase's desktop settings: the Web build runs without Firebase.
            if (Path.GetFileName(path) == "google-services-desktop.json") continue;
            Add(archive, path, folder + "/" + path.Substring(root.Length + 1).Replace('\\', '/'));
        }
    }

    private static void Add(ZipArchive archive, string path, string name)
    {
        using (var from = File.OpenRead(path))
        using (var to = archive.CreateEntry(name, System.IO.Compression.CompressionLevel.Optimal).Open())
            from.CopyTo(to);
    }
}
