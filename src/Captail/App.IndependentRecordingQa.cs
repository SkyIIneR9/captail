#if DEBUG
using System.IO;

namespace Captail;

public partial class App
{
    private async Task RunIndependentRecordingTestAsync()
    {
        Config original = _config!.Clone();
        string root = Path.Combine(AppContext.BaseDirectory, "verification", DateTime.Now.ToString("yyyyMMdd-HHmmss"));
        int exitCode = 0;
        try
        {
            Directory.CreateDirectory(root);
            _config.CaptureMode = "replay";
            _config.ReplayEnabled = true;
            _config.CaptureSource = "desktop";
            _config.BufferSeconds = 12;
            _config.DiskReplayBufferEnabled = Environment.GetCommandLineArgs().Contains("--disk");
            _config.OutputDirectory = root;
            _config.OrganizeReplaysByGame = false;
            _config.Normalize();
            using (var hotkeys = new HotkeyManager("PageUp", "Ctrl+Shift+F9", "Alt+Z", null, "PageDown"))
            {
                bool rejected = false;
                try { hotkeys.Rebind("PageUp", "Ctrl+Shift+F9", "Alt+Z", null, "Prior"); }
                catch (InvalidOperationException) { rejected = true; }
                if (!rejected) throw new Exception("Duplicate recording binding was accepted.");
            }
            if (!await TryStartPipelineCoreAsync(false) || _obs is null)
                throw new Exception("Pipeline did not start.");
            ObsReplayEngine engine = _obs;
            await Task.Delay(5000);
            await ToggleIndependentRecordingAsync();
            if (!engine.IsParallelRecording || !IsReplayRunning) throw new Exception("Both outputs must run.");
            string recording = engine.RecordingPath;
            await Task.Delay(4000);
            string replay = await SaveReplayGuardedAsync(engine);
            if (!engine.IsParallelRecording || !File.Exists(replay)) throw new Exception("Save interrupted recording.");
            await SetReplayEnabledGuardedAsync(false);
            if (!engine.IsParallelRecording || IsReplayRunning || !ReferenceEquals(_obs, engine))
                throw new Exception("Disabling replay interrupted recording.");
            await Task.Delay(2000);
            await SetReplayEnabledGuardedAsync(true);
            if (!engine.IsParallelRecording || !IsReplayRunning) throw new Exception("Replay did not resume.");
            await Task.Delay(3000);
            await ToggleIndependentRecordingAsync();
            if (engine.IsParallelRecording || !IsReplayRunning || !ReferenceEquals(_obs, engine))
                throw new Exception("Stopping recording interrupted replay.");
            var ffmpeg = new FfmpegAdapter();
            double duration = (await ffmpeg.ReadDurationAsync(recording)).TotalSeconds;
            if (duration < 7 || duration > 45) throw new Exception($"Invalid recording duration: {duration}");
            await Task.Delay(3000);
            string after = await SaveReplayGuardedAsync(engine);
            if ((await ffmpeg.ReadDurationAsync(after)).TotalSeconds < 1)
                throw new Exception("Replay after recording is empty.");
            await SetReplayEnabledGuardedAsync(false);
            await ToggleIndependentRecordingAsync();
            if (_obs?.IsParallelRecording != true || IsReplayRunning || _config.ReplayEnabled)
                throw new Exception("Recording-only startup enabled replay preference.");
            await Task.Delay(4000);
            await ToggleIndependentRecordingAsync();
            if (_obs is not null) throw new Exception("Recording-only shutdown left the graph running.");
            File.WriteAllText(Path.Combine(root, "PASS.txt"), $"Concurrent outputs; independent toggles; replay before/after; recording-only; single-key bindings. Recording duration={duration:F3}s");
            Log.Write($"INDEPENDENT_RECORDING_TEST PASS: {root}");
        }
        catch (Exception exception)
        {
            exitCode = 26;
            File.WriteAllText(Path.Combine(root, "FAIL.txt"), exception.ToString());
            Log.Write($"INDEPENDENT_RECORDING_TEST FAIL: {exception}");
        }
        finally
        {
            await StopPipelineCoreAsync();
            _config.CopyFrom(original);
            _config.Save();
        }
        Shutdown(exitCode);
    }
}
#endif
