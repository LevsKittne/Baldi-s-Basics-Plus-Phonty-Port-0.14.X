using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Audio;

namespace PhontyPlus;

[HarmonyPatch]
internal static class AudioPatches {
    private static IEnumerable<MethodBase> TargetMethods() {
        yield return AccessTools.DeclaredMethod(typeof(CoreGameManager), nameof(CoreGameManager.ReturnToMenu));
        yield return AccessTools.DeclaredMethod(typeof(BaseGameManager), nameof(BaseGameManager.RestartLevel));
        yield return AccessTools.DeclaredMethod(typeof(BaseGameManager), nameof(BaseGameManager.LoadNextLevel));
    }

    [HarmonyPrefix]
    private static void RestoreAudio() => Mod.Instance.Deafness.Clear();
}

internal sealed class DeafnessEffect : MonoBehaviour {
    private const float MutedVolume = 0.01f;
    private const float FadeSeconds = 2f;
    private const string EchoMix = "EchoWetMix";

    private HudGauge _gauge;
    private CanvasGroup _subtitles;
    private AudioMixer _mixer;
    private float _volumeBefore;
    private float _subtitlesBefore;
    private float _echoBefore;
    private bool _muted;

    internal void Apply(HudManager hud, PhontyAssets assets, float duration) {
        Clear();
        StartCoroutine(Run(hud.GetComponentInChildren<HudGaugeManager>(), assets, duration));
    }

    internal void Clear() {
        StopAllCoroutines();
        RestoreAudio();
        RestoreSubtitles();
    }

    private void Update() {
        if (_muted && AudioListener.volume > MutedVolume)
            AudioListener.volume = MutedVolume;
    }

    private void OnDisable() => Clear();

    private IEnumerator Run(HudGaugeManager gauges, PhontyAssets assets, float duration) {
        yield return new WaitForSeconds(0.5f);
        if (gauges != null)
            _gauge = gauges.ActivateNewGauge(assets.DeafIcon, duration);

        var subtitles = SubtitleManager.Instance;
        if (!subtitles.TryGetComponent(out _subtitles))
            _subtitles = subtitles.gameObject.AddComponent<CanvasGroup>();
        _subtitlesBefore = _subtitles.alpha;

        _mixer = assets.Mixer;
        if (_mixer != null && _mixer.GetFloat(EchoMix, out _echoBefore))
            _mixer.SetFloat(EchoMix, 1f);
        else
            _mixer = null;

        _volumeBefore = AudioListener.volume;
        AudioListener.volume = Mathf.Min(_volumeBefore, MutedVolume);
        _muted = true;

        for (float elapsed = 0f; elapsed < duration; elapsed += Time.deltaTime) {
            if (_gauge != null)
                _gauge.SetValue(duration, duration - elapsed);
            _subtitles.alpha = Mathf.Lerp(_subtitlesBefore, MutedVolume, elapsed / FadeSeconds);
            yield return null;
        }

        RestoreAudio();
        float fadedAlpha = _subtitles.alpha;
        for (float fade = 0f; fade < FadeSeconds; fade += Time.deltaTime) {
            _subtitles.alpha = Mathf.Lerp(fadedAlpha, _subtitlesBefore, fade / FadeSeconds);
            yield return null;
        }

        RestoreSubtitles();
    }

    private void RestoreSubtitles() {
        if (_subtitles != null)
            _subtitles.alpha = _subtitlesBefore;
        _subtitles = null;
    }

    private void RestoreAudio() {
        if (!_muted)
            return;

        _muted = false;
        AudioListener.volume = _volumeBefore;
        if (_mixer != null)
            _mixer.SetFloat(EchoMix, _echoBefore);
        if (_gauge != null)
            _gauge.Deactivate();
        _mixer = null;
        _gauge = null;
    }
}
