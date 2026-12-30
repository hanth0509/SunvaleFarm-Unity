using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Networking;
#endif

internal static class FarmAdvisorLocalModel
{
    internal enum TutorialAdapter { None, Home, Farm, Trade }

#if UNITY_EDITOR_WIN || (UNITY_ANDROID && !UNITY_EDITOR)
    private const string ModelFile = "qwen2.5-0.5b-instruct-q4_k_m.gguf";
    private const string AdapterFile = "qwen2.5-0.5b-planting-lora.gguf";
    private const long ModelSize = 491400032;
    private const long AdapterSize = 2169760;
    private const string FarmAdapterRevision = "planting-328fb6f1";
    private const string HomeAdapterFile = "qwen2.5-0.5b-home-lora.gguf";
    private const string HomeAdapterRevision = "home-e0fa63d2";
    private const string TradeAdapterFile = "qwen2.5-0.5b-trade-lora.gguf";
    private const string TradeAdapterRevision = "trade-d3eaae1a";
    private static Task<string> _modelPath;
    private static Task<string> _farmAdapterPath;
    private static Task<string> _homeAdapterPath;
    private static Task<string> _tradeAdapterPath;

    [DllImport("sunvale_advisor", CallingConvention = CallingConvention.Cdecl)]
    private static extern int sunvale_generate(byte[] path, byte[] prompt, [Out] byte[] output, int capacity, int threads);
    [DllImport("sunvale_advisor", CallingConvention = CallingConvention.Cdecl)]
    private static extern int sunvale_generate_with_adapter(byte[] path, byte[] adapterPath, byte[] prompt,
        [Out] byte[] output, int capacity, int threads);
#if UNITY_ANDROID && !UNITY_EDITOR
    [DllImport("sunvale_advisor", CallingConvention = CallingConvention.Cdecl)]
    private static extern int sunvale_preload(byte[] path, byte[] adapterPath);
#endif
#endif

    // Unity invokes this on the main thread. Only native inference runs on the worker.
    public static async Task<string> Generate(string prompt, TutorialAdapter adapter = TutorialAdapter.None)
    {
#if UNITY_EDITOR_WIN || (UNITY_ANDROID && !UNITY_EDITOR)
        try
        {
            var (path, adapterPath) = await GetPaths(adapter);
            if (path == null)
                return null;

            return await Task.Run(() =>
            {
                var output = new byte[2048];
                int threads = Math.Max(1, Math.Min(3, System.Environment.ProcessorCount - 1));
                int length = adapterPath != null
                    ? sunvale_generate_with_adapter(Utf8(path), Utf8(adapterPath), Utf8(prompt), output, output.Length, threads)
                    : sunvale_generate(Utf8(path), Utf8(prompt), output, output.Length, threads);
                return length > 0 && length < output.Length ? Encoding.UTF8.GetString(output, 0, length).Trim() : null;
            });
        }
        catch (Exception error)
        {
            Debug.LogWarning($"Farm Advisor local model unavailable: {error.GetType().Name}");
            return null;
        }
#else
        return await Task.FromResult<string>(null);
#endif
    }

#if UNITY_ANDROID && !UNITY_EDITOR
    public static async Task WarmUp(TutorialAdapter adapter)
    {
        await Task.Yield();
        try
        {
            var (path, adapterPath) = await GetPaths(adapter);
            if (path == null)
                return;
            int result = await Task.Run(() => sunvale_preload(Utf8(path), Utf8(adapterPath)));
            if (result != 0)
                Debug.LogWarning($"Farm Advisor preload failed: {result}");
        }
        catch (Exception error)
        {
            Debug.LogWarning($"Farm Advisor preload unavailable: {error.GetType().Name}");
        }
    }
#endif

#if UNITY_EDITOR_WIN || (UNITY_ANDROID && !UNITY_EDITOR)
    private static byte[] Utf8(string value) => Encoding.UTF8.GetBytes(value + "\0");

    private static async Task<(string ModelPath, string AdapterPath)> GetPaths(TutorialAdapter adapter)
    {
        string path = await GetAssetPath(ref _modelPath, ModelFile, ModelSize, "qwen-9217f5d");
        if (path == null || adapter == TutorialAdapter.None)
            return (path, null);

        var adapterTask = adapter switch
        {
            TutorialAdapter.Home => GetAssetPath(ref _homeAdapterPath, HomeAdapterFile, AdapterSize, HomeAdapterRevision),
            TutorialAdapter.Trade => GetAssetPath(ref _tradeAdapterPath, TradeAdapterFile, AdapterSize, TradeAdapterRevision),
            _ => GetAssetPath(ref _farmAdapterPath, AdapterFile, AdapterSize, FarmAdapterRevision)
        };
        string adapterPath = await adapterTask;
        return adapterPath == null ? (null, null) : (path, adapterPath);
    }

    private static Task<string> GetAssetPath(ref Task<string> pending, string filename, long size, string revision)
    {
        // All callers enter on the Unity thread. Share the in-flight APK extraction.
        if (pending == null || pending.IsCanceled || pending.IsFaulted ||
            (pending.Status == TaskStatus.RanToCompletion && pending.Result == null))
            pending = PrepareAsset(filename, size, revision);
        return pending;
    }

    private static async Task<string> PrepareAsset(string filename, long size, string revision)
    {
#if UNITY_EDITOR_WIN
        string localPath = Path.Combine(Application.streamingAssetsPath, "FarmAdvisor", filename);
        return await Task.FromResult(File.Exists(localPath) && new FileInfo(localPath).Length == size ? localPath : null);
#else
        string folder = Path.Combine(Application.persistentDataPath, "FarmAdvisor", revision);
        string destination = Path.Combine(folder, filename);
        if (File.Exists(destination) && new FileInfo(destination).Length == size)
            return destination;

        Directory.CreateDirectory(folder);
        // Android stores StreamingAssets inside the installed APK, and llama.cpp needs a file path.
        string packagedAsset = Application.streamingAssetsPath + "/FarmAdvisor/" + filename;
        string temporary = destination + ".part";
        try
        {
            using (var reader = new UnityWebRequest(packagedAsset, UnityWebRequest.kHttpVerbGET))
            {
                reader.downloadHandler = new DownloadHandlerFile(temporary);
                var operation = reader.SendWebRequest();
                while (!operation.isDone)
                    await Task.Yield();
                if (reader.result != UnityWebRequest.Result.Success)
                    return null;
            }

            if (new FileInfo(temporary).Length != size)
                return null;
            if (File.Exists(destination))
                File.Delete(destination);
            File.Move(temporary, destination);
            return destination;
        }
        finally
        {
            if (File.Exists(temporary))
                File.Delete(temporary);
        }
#endif
    }
#endif
}
