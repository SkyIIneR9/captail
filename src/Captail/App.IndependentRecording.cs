using System.Diagnostics;
using System.Windows.Controls;

namespace Captail;

public partial class App
{
    private int _recordingToggleBusy;
    private MenuItem? _recordingMenuItem;
    private readonly List<Task> _recordingFinalizations = [];
    private bool CaptureDesired => _config?.ReplayEnabled == true || _obs?.IsParallelRecording == true;

    private async Task ToggleIndependentRecordingAsync()
    {
        if (_settingsWindow?.IsCapturingHotkey == true || _uiOnly || Volatile.Read(ref _exiting) != 0)
            return;
        if (_config?.CaptureMode == "recording")
        {
            await ToggleReplayAsync();
            return;
        }
        if (Interlocked.Exchange(ref _recordingToggleBusy, 1) != 0) return;
        var elapsed = Stopwatch.StartNew();
        string? completedPath = null;
        string game = "";
        await _pipelineGate.WaitAsync();
        try
        {
            if (Volatile.Read(ref _exiting) != 0) return;
            if (_obs?.IsParallelRecording == true)
            {
                game = _obs.RecordingGameExecutable;
                completedPath = await RunOnObsThreadAsync(_obs.StopParallelRecording);
                ShowOverlayNotification("■", Localization.Text("L.Notify.RecordingStoppedTitle"),
                    Localization.Text("L.Notify.RecordingFinalizing"), OverlayTone.Neutral);
                if (_config?.ReplayEnabled != true)
                    await StopPipelineCoreAsync();
            }
            else
            {
                if (!await TryStartPipelineCoreAsync(showError: true)) return;
                await RunOnObsThreadAsync(_obs!.StartParallelRecording);
                // Present immediately after OBS accepts the output, before disk/config/UI work.
                ShowOverlayNotification("●", Localization.Text("L.Notify.RecordingStartedTitle"),
                    Localization.Text("L.Notify.RecordingStartedDetail"), OverlayTone.Success);
                Log.Write($"Recording hotkey to notification: {elapsed.ElapsedMilliseconds} ms.");
            }
            UpdateUiState();
        }
        catch (Exception exception)
        {
            Log.Write($"Independent recording failed: {exception}");
            ShowOverlayNotification("!", Localization.Text("L.Notify.CaptureFailed"), exception.Message, OverlayTone.Error);
            if (_obs?.IsParallelRecording != true && _config?.ReplayEnabled != true)
                await StopPipelineCoreAsync();
        }
        finally
        {
            _pipelineGate.Release();
            Interlocked.Exchange(ref _recordingToggleBusy, 0);
        }
        if (!string.IsNullOrEmpty(completedPath))
        {
            Task finalization = FinishIndependentRecordingAsync(completedPath, game);
            _recordingFinalizations.Add(finalization);
            try { await finalization; }
            finally { _recordingFinalizations.Remove(finalization); }
        }
    }

    private async Task FinishIndependentRecordingAsync(string path, string game)
    {
        try
        {
            await new FfmpegAdapter().FinalizeRecordingAsync(path);
            string routed = ReplayPaths.RouteSavedReplay(_config!, path, game);
            _settingsWindow?.NotifyReplaySaved(routed);
            ShowOverlayNotification("✓", Localization.Text("L.Notify.RecordingSavedTitle"),
                System.IO.Path.GetFileName(routed), OverlayTone.Success);
        }
        catch (Exception exception)
        {
            Log.Write($"Recording finalization failed; original retained at {path}: {exception}");
            ShowOverlayNotification("!", Localization.Text("L.Notify.SaveError"), exception.Message, OverlayTone.Error);
        }
    }
}
