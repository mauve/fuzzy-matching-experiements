using System.Diagnostics;
using System.Runtime.InteropServices;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Jobs;
using BenchmarkDotNet.Order;

namespace AsciiFuzzyBench.Benchmarks;

[Orderer(SummaryOrderPolicy.FastestToSlowest)]
[Config(typeof(ColdStartConfig))]
public class ColdStartBenchmarks
{
    private sealed class ColdStartConfig : ManualConfig
    {
        public ColdStartConfig()
        {
            AddJob(Job.ShortRun
                .WithId("ColdStart")
                .WithInvocationCount(1)
                .WithUnrollFactor(1));
        }
    }

    private static readonly string[] Queries =
    [
        "webpu grp gr",
        "stor acc show",
        "compute vmss update"
    ];

    private string _dotNetCliPath = string.Empty;
    private string _jitDllPath = string.Empty;
    private string _nativeAotExecutablePath = string.Empty;

    [ParamsSource(nameof(GetQueries))]
    public string Query { get; set; } = string.Empty;

    public IEnumerable<string> GetQueries() => Queries;

    [GlobalSetup]
    public void GlobalSetup()
    {
        var projectRoot = FindProjectRoot(AppContext.BaseDirectory);
        var projectPath = Path.Combine(projectRoot, "AsciiFuzzyBench.csproj");
        var outputRoot = Path.Combine(projectRoot, "bin", "Release", "cold-start");
        var jitOutput = Path.Combine(outputRoot, "jit");
        var nativeAotOutput = Path.Combine(outputRoot, "nativeaot");
        var rid = ResolveRuntimeIdentifier();

        _dotNetCliPath = ResolveDotNetCliPath();
        _jitDllPath = Path.Combine(jitOutput, "AsciiFuzzyBench.dll");
        _nativeAotExecutablePath = Path.Combine(
            nativeAotOutput,
            RuntimeInformation.IsOSPlatform(OSPlatform.Windows) ? "AsciiFuzzyBench.exe" : "AsciiFuzzyBench");

        if (!File.Exists(_jitDllPath))
        {
            RunDotNetPublish(
                _dotNetCliPath,
                projectPath,
                jitOutput,
                additionalArgs:
                [
                    "-f", "net10.0",
                    "--self-contained", "false"
                ]);
        }

        if (!File.Exists(_nativeAotExecutablePath))
        {
            RunDotNetPublish(
                _dotNetCliPath,
                projectPath,
                nativeAotOutput,
                additionalArgs:
                [
                    "-f", "net10.0",
                    "-r", rid,
                    "-p:PublishAot=true",
                    "--self-contained", "true"
                ]);
        }

        if (!File.Exists(_jitDllPath))
        {
            throw new FileNotFoundException($"JIT publish output was not found: {_jitDllPath}");
        }

        if (!File.Exists(_nativeAotExecutablePath))
        {
            throw new FileNotFoundException($"NativeAOT publish output was not found: {_nativeAotExecutablePath}");
        }
    }

    [Benchmark(Baseline = true)]
    public int JitOptimizedColdStart()
    {
        return RunProcess(
            _dotNetCliPath,
            [
                _jitDllPath,
                "--cold-start",
                "optimized",
                Query
            ]);
    }

    [Benchmark]
    public int NativeAotOptimizedColdStart()
    {
        return RunProcess(
            _nativeAotExecutablePath,
            [
                "--cold-start",
                "optimized",
                Query
            ]);
    }

    private static int RunProcess(string fileName, IReadOnlyList<string> args)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = fileName,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        foreach (var argument in args)
        {
            startInfo.ArgumentList.Add(argument);
        }

        using var process = Process.Start(startInfo)
            ?? throw new InvalidOperationException($"Failed to start process: {fileName}");

        var stdout = process.StandardOutput.ReadToEnd();
        var stderr = process.StandardError.ReadToEnd();
        process.WaitForExit();

        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException(
                $"Process failed with exit code {process.ExitCode}. Command: {fileName} {string.Join(" ", args)}\n{stderr}");
        }

        if (!int.TryParse(stdout.Trim(), out var score))
        {
            throw new InvalidOperationException(
                $"Expected integer output from child process but got: '{stdout.Trim()}'. stderr: {stderr}");
        }

        return score;
    }

    private static void RunDotNetPublish(
        string dotNetCliPath,
        string projectPath,
        string outputDirectory,
        IReadOnlyList<string> additionalArgs)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = dotNetCliPath,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        startInfo.ArgumentList.Add("publish");
        startInfo.ArgumentList.Add(projectPath);
        startInfo.ArgumentList.Add("-c");
        startInfo.ArgumentList.Add("Release");
        startInfo.ArgumentList.Add("--nologo");
        startInfo.ArgumentList.Add("-o");
        startInfo.ArgumentList.Add(outputDirectory);

        foreach (var arg in additionalArgs)
        {
            startInfo.ArgumentList.Add(arg);
        }

        using var process = Process.Start(startInfo)
            ?? throw new InvalidOperationException("Failed to start dotnet publish process.");

        var stdout = process.StandardOutput.ReadToEnd();
        var stderr = process.StandardError.ReadToEnd();
        process.WaitForExit();

        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException(
                $"dotnet publish failed with exit code {process.ExitCode}.\nSTDOUT:\n{stdout}\nSTDERR:\n{stderr}");
        }
    }

    private static string ResolveRuntimeIdentifier()
    {
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            return RuntimeInformation.ProcessArchitecture switch
            {
                Architecture.X64 => "win-x64",
                Architecture.Arm64 => "win-arm64",
                _ => throw new NotSupportedException("Only x64 and arm64 are supported for Windows.")
            };
        }

        if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
        {
            return RuntimeInformation.ProcessArchitecture switch
            {
                Architecture.X64 => "linux-x64",
                Architecture.Arm64 => "linux-arm64",
                _ => throw new NotSupportedException("Only x64 and arm64 are supported for Linux.")
            };
        }

        if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
        {
            return RuntimeInformation.ProcessArchitecture switch
            {
                Architecture.X64 => "osx-x64",
                Architecture.Arm64 => "osx-arm64",
                _ => throw new NotSupportedException("Only x64 and arm64 are supported for macOS.")
            };
        }

        throw new NotSupportedException("Unsupported OS platform.");
    }

    private static string ResolveDotNetCliPath()
    {
        var executableName = RuntimeInformation.IsOSPlatform(OSPlatform.Windows) ? "dotnet.exe" : "dotnet";

        var dotnetRoot = Environment.GetEnvironmentVariable("DOTNET_ROOT");
        if (!string.IsNullOrWhiteSpace(dotnetRoot))
        {
            var candidate = Path.Combine(dotnetRoot, executableName);
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        var processPath = Environment.ProcessPath;
        if (!string.IsNullOrWhiteSpace(processPath) &&
            string.Equals(Path.GetFileName(processPath), executableName, StringComparison.OrdinalIgnoreCase))
        {
            return processPath;
        }

        throw new InvalidOperationException(
            $"Could not resolve '{executableName}'. Set DOTNET_ROOT to a valid .NET SDK installation directory.");
    }

    private static string FindProjectRoot(string startPath)
    {
        var current = new DirectoryInfo(startPath);
        while (current is not null)
        {
            var candidate = Path.Combine(current.FullName, "AsciiFuzzyBench.csproj");
            if (File.Exists(candidate))
            {
                return current.FullName;
            }

            current = current.Parent;
        }

        throw new InvalidOperationException("Could not locate project root containing AsciiFuzzyBench.csproj.");
    }
}
