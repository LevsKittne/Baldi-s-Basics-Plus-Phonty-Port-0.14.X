using System.Collections;
using System.Globalization;
using System.Linq;
using HarmonyLib;
using MTM101BaldAPI.Components.Animation;
using TMPro;
using UnityEngine;

namespace PhontyPlus;

public sealed class Phonty : NPC, IClickable<int> {
    private static Mod Plugin => Mod.Instance;
    private static PhontyAssets Assets => Plugin.Assets;
    private static PhontySettings Settings => Plugin.Settings;
    private const string IdleAnimation = "Idle";
    private const string EmergeAnimation = "Emerge";
    private const string ChaseAnimation = "Chase";
    private const string ChasePose = "ChasePose";

    private CustomSpriteRendererAnimator _animator;
    private AudioManager _audio;
    private TMP_Text _counter;
    private NoLateIcon _mapIcon;
    private int? _displayedSeconds;

    internal void PreparePrefab(Sprite idle) {
        gameObject.AddComponent<CustomSpriteRendererAnimator>().renderer = spriteRenderer[0];
        spriteRenderer[0].sprite = idle;
    }

    public override void Initialize() {
        base.Initialize();
        _audio = GetComponent<AudioManager>();
        _animator = GetComponent<CustomSpriteRendererAnimator>();
        _animator.AddAnimation(IdleAnimation, new SpriteAnimation(new[] { Assets.Idle }, 1f));
        _animator.AddAnimation(EmergeAnimation, new SpriteAnimation(Assets.EmergeFrames, 1f));
        _animator.AddAnimation(ChaseAnimation, new SpriteAnimation(Assets.ChaseFrames, 0.5f));
        _animator.AddAnimation(ChasePose, new SpriteAnimation(new[] { Assets.EmergeFrames.Last() }, 1f));

        Navigator.Entity.SetHeight(7f);
        gameObject.layer = LayerMask.NameToLayer("ClickableEntities");
        behaviorStateMachine.ChangeState(new PlayingMusic(this, false));
        StartCoroutine(CreateDisplays());
    }

    private IEnumerator CreateDisplays() {
        yield return null;
        Assets.LoadPresentation(Plugin);
        var counter = Assets.CounterPrefab;
        if (counter != null) {
            var display = Instantiate(counter.transform.parent, transform);
            display.localPosition = Vector3.up * 3f;
            display.localScale = Vector3.one * 0.7f;
            _counter = display.GetChild(counter.transform.GetSiblingIndex()).GetComponent<TMP_Text>();
            display.gameObject.SetActive(true);
        }

        if (Assets.MapIconPrefab != null && ec.map != null) {
            _mapIcon = (NoLateIcon)ec.map.AddIcon(Assets.MapIconPrefab, transform, Color.white);
            _mapIcon.spriteRenderer.sprite = Assets.Idle;
            Destroy(_mapIcon.GetComponent<Animator>());
        }

        ShowCountdown(_displayedSeconds);
    }

    private void ShowCountdown(int? seconds) {
        _displayedSeconds = seconds;
        bool visible = seconds.HasValue;
        int remaining = seconds.GetValueOrDefault();
        if (_counter != null) {
            _counter.gameObject.SetActive(visible);
            if (visible)
                _counter.SetText(string.Concat(remaining.ToString(CultureInfo.InvariantCulture).Select(digit => $"<sprite={digit}>")));
        }

        if (_mapIcon != null) {
            _mapIcon.gameObject.SetActive(visible);
            if (visible) {
                _mapIcon.timeText.text = $"{remaining / 60}:{remaining % 60:00}";
                _mapIcon.UpdatePosition(ec.map);
            }
        }
    }

    public void Clicked(int player) {
        if (!ClickableHidden())
            behaviorStateMachine.ChangeState(new PlayingMusic(this, true));
    }

    public bool ClickableHidden() => behaviorStateMachine.CurrentState is Chasing;
    public bool ClickableRequiresNormalHeight() => false;
    public void ClickableSighted(int player) { }
    public void ClickableInSight(int player) { }
    public void ClickableUnsighted(int player) { }

    private void CatchPlayer(Transform player) {
        var core = CoreGameManager.Instance;
        if (Settings.NonLethal.Value || core.currentMode == Mode.Free) {
            core.audMan.PlaySingle(Assets.Shockwave);
            Plugin.Deafness.Apply(core.GetHud(0), Assets, Settings.DeafTime.Value);
            behaviorStateMachine.ChangeState(new PlayingMusic(this, true));
            return;
        }

        Time.timeScale = 0f;
        MusicManager.Instance.StopMidi();
        core.disablePause = true;

        var camera = core.GetCamera(0);
        camera.UpdateTargets(transform, 0);
        camera.offestPos = (player.position - transform.position).normalized * 2f + Vector3.up;
        camera.SetControllable(false);
        camera.matchTargetRotation = false;

        core.audMan.volumeModifier = 0.6f;
        core.audMan.PlaySingle(Assets.Shockwave);
        core.StartCoroutine(Traverse.Create(core).Method("EndSequence").GetValue<IEnumerator>());
        InputManager.Instance.Rumble(1f, 2f);
    }

    private sealed class PlayingMusic : NpcState {
        private readonly Phonty _owner;
        private readonly bool _playWindUp;
        private float _remaining = Settings.WindUpTime.Value;

        internal PlayingMusic(Phonty owner, bool playWindUp) : base(owner) {
            _owner = owner;
            _playWindUp = playWindUp;
        }

        public override void Enter() {
            base.Enter();
            ChangeNavigationState(new NavigationState_DoNothing(_owner, 63));
            _owner.Navigator.SetSpeed(0f);
            _owner.Navigator.maxSpeed = 0f;
            _owner.ShowCountdown(Mathf.Max(0, (int)_remaining));
            _owner._animator.SetDefaultAnimation(IdleAnimation, 1f);
            _owner._animator.Play(IdleAnimation, 1f);

            var audio = _owner._audio;
            audio.FlushQueue(true);
            if (_playWindUp)
                audio.PlaySingle(Assets.WindUp);
            if (Assets.Records.Length > 0)
                audio.QueueRandomAudio(Assets.Records);
            audio.SetLoop(true);
        }

        public override void Update() {
            _remaining -= Time.deltaTime * _owner.ec.NpcTimeScale;
            int seconds = Mathf.Max(0, (int)_remaining);
            if (seconds != _owner._displayedSeconds)
                _owner.ShowCountdown(seconds);
            if (_remaining <= 0f)
                _owner.behaviorStateMachine.ChangeState(new Chasing(_owner));
        }
    }

    private sealed class Chasing : NpcState {
        private readonly Phonty _owner;
        private readonly PlayerManager _target;
        private readonly NavigationState_TargetPlayer _navigation;
        private bool _caughtPlayer;

        internal Chasing(Phonty owner) : base(owner) {
            _owner = owner;
            _target = owner.ec.Players[0];
            _navigation = new NavigationState_TargetPlayer(owner, 64, _target.transform.position);
        }

        public override void Enter() {
            base.Enter();
            ChangeNavigationState(_navigation);
            _owner.ShowCountdown(null);
            _owner._audio.FlushQueue(true);
            _owner._audio.QueueAudio(Assets.Intro, true);
            _owner._animator.Play(EmergeAnimation, 1f);
            _owner._animator.SetDefaultAnimation(ChasePose, 1f);
            _owner.StartCoroutine(Emerge());
        }

        public override void DestinationEmpty() => ChangeNavigationState(new NavigationState_WanderRandom(_owner, 32));

        public override void PlayerInSight(PlayerManager player) {
            if (player != _target)
                return;

            ChangeNavigationState(_navigation);
            _navigation.UpdatePosition(player.transform.position);
        }

        public override void OnStateTriggerEnter(Entity otherEntity, Collider other, bool validCollision) {
            if (!validCollision || _caughtPlayer)
                return;

            var player = other.GetComponentInParent<PlayerManager>();
            if (player == null)
                return;

            _caughtPlayer = true;
            _owner.CatchPlayer(player.transform);
        }

        private IEnumerator Emerge() {
            while (_owner._audio.QueuedAudioIsPlaying)
                yield return null;
            if (_owner.behaviorStateMachine.CurrentState != this)
                yield break;

            _owner._audio.QueueAudio(Assets.ChaseLoop, true);
            _owner._audio.SetLoop(true);
            _owner._animator.SetDefaultAnimation(ChaseAnimation, 1f);
            _owner._animator.Play(ChaseAnimation, 1f, true);
            _owner.Navigator.SetSpeed(4f);
            _owner.Navigator.maxSpeed = Settings.ChaseSpeed.Value;
        }
    }
}
