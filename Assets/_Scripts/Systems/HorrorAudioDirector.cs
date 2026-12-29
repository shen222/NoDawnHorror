using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

// Scene-local music transport. Uses the supplied renders without generating or reconstructing audio.
[DisallowMultipleComponent]
public sealed class HorrorAudioDirector : MonoBehaviour
{
    public enum AudioState { Exploration, Proximity, Combat, Aftermath, Silent }
    public enum HallwayVersion { RustedStrings, Extended }

    [Header("Player and location")]
    public TankControls player;
    public CamSwitcher[] finalHallwayZones = Array.Empty<CamSwitcher>();
    public HallwayVersion hallwayVersion = HallwayVersion.RustedStrings;
    public AudioMixerGroup outputGroup;

    [Header("Approved audio")]
    public AudioClip roomTone, closingIn, lastPulse, stillAir;
    public AudioClip hallwayExtended, hallwayRustedStrings;

    [Header("Mix")]
    [Range(0, 1)] public float masterVolume = .6f;
    [Range(0, 1)] public float roomToneVolume = .12f;
    [Range(0, 1)] public float proximityVolume = .18f;
    [Range(0, 1)] public float combatVolume = .26f;
    [Range(0, 1)] public float aftermathVolume = .18f;
    [Range(0, 1)] public float hallwayVolume = .25f;
    [Range(0, 1)] public float explorationMusicVolume = .10f;
    [Range(0, 1)] public float bloodPoolMusicVolume = .035f;

    [Header("Threat detection")]
    [Min(1)] public float proximityDistance = 16f;
    [Min(1)] public float combatDistance = 14f;
    [Min(1)] public float combatReleaseDistance = 22f;
    [Min(.1f)] public float maximumFloorDifference = 3.25f;
    [Min(0)] public float disengageDelay = 3f;
    [Min(.05f)] public float scanInterval = .15f;

    [Header("Playback ranges (seconds)")]
    public float proximityLoopStart = 10f;
    public float proximityLoopEnd = 28.5f;
    [Tooltip("Skip the proximity-to-combat introduction already baked into Last Pulse.")]
    public float combatLoopStart = 16f;
    public float combatLoopEnd = 135f;

    public AudioState CurrentState { get; private set; }
    public int NearbyThreatCount { get; private set; }
    public bool InFinalHallway { get; private set; }

    private HealthManager health;
    private ExplorationCameraRig rig;
    private readonly HashSet<ZombieAI> engaged = new HashSet<ZombieAI>();
    private readonly List<AudioSource> sources = new List<AudioSource>();
    private readonly HashSet<AudioSource> pausedSources = new HashSet<AudioSource>();
    private LoopLayer poolLayer;
    private Bounds poolBounds;
    private bool hasPoolBounds;
    [Range(0, 1)] public float bloodPoolVolume = .16f;
    private LoopLayer explorationLayer, proximityLayer, combatLayer;
    private bool hasMainTheme;
    private AudioSource aftermathSource;
    private LoopLayer doorCueLayer;
    private OpenableDoor cueDoor;
    private bool doorCueStarted, doorCueActive;
    private float scanAt, stateElapsed, lastThreatAt, hallwayHeldUntil, proximityStrength;
    private bool initialized, paused;

    private void Start()
    {
        if (player == null) player = FindFirstObjectByType<TankControls>();
        health = player != null ? player.GetComponent<HealthManager>() : null;
        AudioClip mainTheme = Resources.Load<AudioClip>("AreaAudio/FinalHallway_DistantCurrent");
        hasMainTheme = mainTheme != null;
        explorationLayer = new LoopLayer(this, "Distant Current", hasMainTheme ? mainTheme : roomTone,
            0, 0, hasMainTheme ? 3f : .8f, true);
        proximityLayer = new LoopLayer(this, "Closing In", closingIn, proximityLoopStart, proximityLoopEnd, 1.5f, false);
        combatLayer = new LoopLayer(this, "Last Pulse", lastPulse, combatLoopStart, combatLoopEnd, 2.5f, false);
        var elevator = FindFirstObjectByType<BloodPoolElevator>();
        if (elevator != null && elevator.transform.parent != null)
        {
            foreach (var mesh in elevator.transform.parent.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!mesh.name.StartsWith("Bloodpool_complex", StringComparison.OrdinalIgnoreCase)) continue;
                if (!hasPoolBounds) poolBounds = mesh.bounds;
                else poolBounds.Encapsulate(mesh.bounds);
                hasPoolBounds = true;
            }
            poolBounds.Expand(1f);
        }
        if (hasPoolBounds)
            poolLayer = new LoopLayer(this, "Blood Pool air", Resources.Load<AudioClip>("AreaAudio/BloodPoolAmbience"), 0, 0, 2f, true);
        AudioClip doorCue = hallwayVersion == HallwayVersion.RustedStrings ? hallwayRustedStrings : hallwayExtended;
        doorCueLayer = new LoopLayer(this, "Door 2 SM3 score", doorCue, 0, 0, 3f, true);
        foreach (var openable in FindObjectsByType<OpenableDoor>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (openable.gameObject.scene != gameObject.scene ||
                !string.Equals(openable.name, "door2_SM3", StringComparison.OrdinalIgnoreCase)) continue;
            cueDoor = openable;
            cueDoor.FullyOpened += BeginDoorCue;
            if (cueDoor.IsOpen) BeginDoorCue();
            break;
        }
        aftermathSource = MakeSource("Still Air", stillAir);
        CurrentState = AudioState.Exploration;
        initialized = true;
    }

    private void Update()
    {
        if (!initialized) return;
        if (Time.timeScale <= 0) { SetPaused(true); return; }
        SetPaused(false);
        float dt = Time.deltaTime;
        stateElapsed += dt;
        if (player == null || health != null && health.IsDead)
        {
            engaged.Clear();
            ChangeState(AudioState.Silent);
        }
        else if (Time.time >= scanAt)
        {
            scanAt = Time.time + Mathf.Max(.05f, scanInterval);
            ScanThreats();
        }

        if (CurrentState == AudioState.Aftermath &&
            (stillAir == null || stateElapsed >= stillAir.length))
            ChangeState(AudioState.Exploration);

        // Story camera cuts do not reset the transport; dialogue only softens its mix.
        float duck = StoryCameraDirector.IsPlaying || DialogueSystem.BlocksPlayer ? .55f : 1f;
        float gain = masterVolume * duck;
        bool peaceful = CurrentState == AudioState.Exploration;
        bool insidePool = hasPoolBounds && player != null && poolBounds.Contains(player.transform.position);
        bool useAreaBed = peaceful && !doorCueActive;
        poolLayer?.Tick(dt, useAreaBed && insidePool && !InFinalHallway ? bloodPoolVolume * gain : 0, 1.6f);
        float explorationVolume = hasMainTheme
            ? (insidePool || InFinalHallway ? bloodPoolMusicVolume : explorationMusicVolume)
            : (insidePool ? 0 : roomToneVolume);
        explorationLayer.Tick(dt, useAreaBed ? explorationVolume * gain : 0, 1.6f);
        doorCueLayer.Tick(dt, peaceful && doorCueActive ? hallwayVolume * gain : 0, 1.6f);
        proximityLayer.Tick(dt, CurrentState == AudioState.Proximity ?
            proximityVolume * Mathf.Lerp(.25f, 1f, proximityStrength) * gain : 0, 1f);
        combatLayer.Tick(dt, CurrentState == AudioState.Combat ? combatVolume * gain : 0,
            CurrentState == AudioState.Aftermath ? .3f : .8f);
        float aftermathTarget = CurrentState == AudioState.Aftermath ? aftermathVolume * gain : 0;
        aftermathSource.volume = Mathf.Lerp(aftermathSource.volume, aftermathTarget, 1 - Mathf.Exp(-dt / .35f));
        if (aftermathTarget == 0 && aftermathSource.volume < .0005f && aftermathSource.isPlaying)
            aftermathSource.Stop();
    }

    // A camera-independent sample, also used by controlled Play-mode verification.
    internal void ScanThreats()
    {
        if (player == null) return;
        if (rig == null) rig = FindFirstObjectByType<ExplorationCameraRig>();
        bool hallway = false;
        if (rig != null && rig.CurrentZone != null)
            foreach (var zone in finalHallwayZones)
                if (zone != null && zone == rig.CurrentZone) { hallway = true; break; }
        if (hallway) hallwayHeldUntil = Time.time + 1f;
        InFinalHallway = hallway || Time.time < hallwayHeldUntil;
        if (InFinalHallway) doorCueActive = false;

        float nearest = float.PositiveInfinity;
        int threats = 0;
        var enemies = ZombieAI.ActiveEnemies;
        for (int i = 0; i < enemies.Count; i++)
        {
            var enemy = enemies[i];
            if (!enemy.useEncounterMusic || !enemy.isActiveAndEnabled || !enemy.CanBeShoved) continue;
            Vector3 offset = enemy.transform.position - player.transform.position;
            if (Mathf.Abs(offset.y) > maximumFloorDifference) continue;
            offset.y = 0;
            float distance = offset.magnitude;
            nearest = Mathf.Min(nearest, distance);
            float range = engaged.Contains(enemy) ? combatReleaseDistance : combatDistance;
            if (!enemy.IsAlerted || distance > range) continue;
            engaged.Add(enemy);
            threats++;
        }
        NearbyThreatCount = threats;
        proximityStrength = Mathf.Clamp01(1 - nearest / Mathf.Max(1, proximityDistance));

        if (threats > 0)
        {
            lastThreatAt = Time.time;
            ChangeState(AudioState.Combat);
            return;
        }

        if (CurrentState == AudioState.Combat)
        {
            bool allDefeated = engaged.Count > 0;
            foreach (var enemy in engaged)
                if (enemy != null && enemy.CanBeShoved) { allDefeated = false; break; }
            if (allDefeated)
            {
                engaged.Clear();
                ChangeState(AudioState.Aftermath);
                return;
            }
            // Losing a living enemy is disengagement, not a confirmed kill.
            if (Time.time - lastThreatAt < disengageDelay) return;
            engaged.Clear();
        }

        if (CurrentState == AudioState.Aftermath) return;
        ChangeState(nearest < proximityDistance ? AudioState.Proximity : AudioState.Exploration);
    }

    private void BeginDoorCue()
    {
        if (doorCueStarted || InFinalHallway) return;
        doorCueStarted = doorCueActive = true;
    }

    private void OnDestroy()
    {
        if (cueDoor != null) cueDoor.FullyOpened -= BeginDoorCue;
    }

    private void ChangeState(AudioState next)
    {
        if (next == CurrentState) return;
        CurrentState = next;
        stateElapsed = 0;
        if (next == AudioState.Aftermath && stillAir != null)
        {
            aftermathSource.Stop();
            aftermathSource.volume = 0;
            aftermathSource.time = 0;
            aftermathSource.Play();
        }
    }

    private AudioSource MakeSource(string label, AudioClip clip)
    {
        var child = new GameObject(label);
        child.transform.SetParent(transform, false);
        var source = child.AddComponent<AudioSource>();
        source.clip = clip;
        source.playOnAwake = false;
        source.loop = false;
        source.volume = 0;
        source.spatialBlend = 0;
        source.dopplerLevel = 0;
        source.reverbZoneMix = 0;
        source.priority = 160;
        source.outputAudioMixerGroup = outputGroup;
        sources.Add(source);
        return source;
    }

    private void SetPaused(bool value)
    {
        if (value == paused) return;
        paused = value;
        if (value)
        {
            pausedSources.Clear();
            foreach (var source in sources)
                if (source != null && source.isPlaying) { source.Pause(); pausedSources.Add(source); }
        }
        else
        {
            foreach (var source in pausedSources)
                if (source != null) source.UnPause();
            pausedSources.Clear();
        }
    }

    private void OnDisable()
    {
        foreach (var source in sources) if (source != null) source.Stop();
        engaged.Clear();
        NearbyThreatCount = 0;
        scanAt = 0;
        stateElapsed = 0;
        CurrentState = AudioState.Exploration;
        doorCueLayer?.Reset();
        poolLayer?.Reset();
        explorationLayer?.Reset(); proximityLayer?.Reset(); combatLayer?.Reset();
        pausedSources.Clear();
        paused = false;
    }

    // Overlap two transports at a segment boundary instead of hard-looping a rendered intro/tail.
    private sealed class LoopLayer
    {
        private readonly AudioSource[] pair;
        private readonly float start, end, crossfade;
        private readonly bool resume;
        private float gain, blend, savedTime;
        private int active;
        private bool running, blending;
        public LoopLayer(HorrorAudioDirector owner, string label, AudioClip clip,
            float segmentStart, float segmentEnd, float overlap, bool keepPosition)
        {
            pair = new[] { owner.MakeSource(label + " A", clip), owner.MakeSource(label + " B", clip) };
            if (clip != null)
            {
                start = Mathf.Clamp(segmentStart, 0, Mathf.Max(0, clip.length - .1f));
                end = segmentEnd > start ? Mathf.Min(segmentEnd, clip.length) : clip.length;
                crossfade = Mathf.Min(overlap, (end - start) * .25f);
            }
            resume = keepPosition;
            savedTime = start;
        }
        public void Tick(float dt, float target, float fade)
        {
            if (pair[0].clip == null || end - start < .1f) return;
            gain = Mathf.Lerp(gain, target, 1 - Mathf.Exp(-dt / Mathf.Max(.05f, fade)));
            if (target <= 0 && gain < .0005f)
            {
                if (running)
                {
                    savedTime = resume ? pair[active].time : start;
                    pair[0].Stop(); pair[1].Stop();
                    running = blending = false;
                }
                pair[0].volume = pair[1].volume = 0;
                return;
            }
            if (!running)
            {
                active = 0; blending = false;
                pair[0].time = Mathf.Clamp(savedTime, start, Mathf.Max(start, end - crossfade));
                pair[0].Play();
                running = true;
            }
            var current = pair[active];
            var next = pair[1 - active];
            if (!blending && current.time >= end - crossfade)
            {
                next.volume = 0; next.time = start; next.Play(); blend = 0; blending = true;
            }
            if (blending)
            {
                blend = Mathf.Min(1, blend + dt / Mathf.Max(.05f, crossfade));
                current.volume = gain * Mathf.Cos(blend * Mathf.PI * .5f);
                next.volume = gain * Mathf.Sin(blend * Mathf.PI * .5f);
                if (blend >= 1) { current.Stop(); active = 1 - active; blending = false; }
            }
            else { current.volume = gain; next.volume = 0; }
        }
        public void Reset()
        {
            running = blending = false; gain = 0; savedTime = start;
        }
    }
}
