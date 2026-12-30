using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class MorgueInspection : MonoBehaviour
{
    internal static readonly HashSet<MorgueInspection> Available = new HashSet<MorgueInspection>();
    internal static MorgueInspection Current { get; private set; }
    [SerializeField] private Transform approachPoint, headHotspot;
    [SerializeField] private StoryFocusShot shot;
    [SerializeField] private Light inspectionLight;
    [SerializeField] private Transform concealedKey;
    private const float ReachSeconds = .68f;
    private const float SearchSeconds = 2f;
    private const float WithdrawSeconds = .72f;
    private const float DisplaySeconds = 1.15f;
    private const float LowerSeconds = .45f;
    [SerializeField, Min(.2f)] private float interactionRange = InteractionReach.MaximumRange;
    [SerializeField, Min(.02f)] private float hotspotRadius = .22f;

    private PlayerItemInteraction interaction;
    private StoryCameraDirector director;
    private bool previousCursorVisible, returning;
    private CursorLockMode previousCursorLock;
    private readonly MorgueSearchHand hand = new MorgueSearchHand();
    private Transform carriedKey;
    private Camera viewCamera;
    private AudioSource searchAudio;
    private AudioClip searchSound, keyClink;
    private bool searchSoundPlayed;
    private Vector3 originalCameraPosition, originalFocusPosition;
    private bool movedCamera;
    private float searchAt;
    private bool searching, keyFound;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetRegistry() { Available.Clear(); Current = null; }

    private void OnEnable()
    {
        Available.Add(this);
        if (shot == null) return;
        shot.onFinished.AddListener(EndView);
        shot.onCancelled.AddListener(EndView);
    }

    private void OnDisable()
    {
        Available.Remove(this);
        if (Current == this)
        {
            if (director != null) director.CancelShot();
            EndView();
        }
        if (shot == null) return;
        shot.onFinished.RemoveListener(EndView);
        shot.onCancelled.RemoveListener(EndView);
    }

    internal bool TryGetDistance(TankControls player, out float distance)
    {
        distance = float.PositiveInfinity;
        if (Current != null || approachPoint == null || headHotspot == null || shot == null ||
            player == null || player.gameObject.scene != gameObject.scene) return false;
        Vector3 eye = player.transform.position + Vector3.up * 1.05f;
        Vector3 delta = approachPoint.position - eye;
        distance = delta.magnitude;
        if (!InteractionReach.Contains(delta, interactionRange)) return false;
        foreach (var hit in Physics.RaycastAll(eye, delta, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            if (!hit.transform.IsChildOf(player.transform)) return false;
        return true;
    }

    internal bool TryOpen(TankControls player, PlayerItemInteraction owner)
    {
        if (owner == null || !TryGetDistance(player, out _)) return false;
        foreach (var rig in FindObjectsByType<ExplorationCameraRig>(FindObjectsSortMode.None))
        {
            if (rig.player != player) continue;
            director = rig.GetComponent<StoryCameraDirector>();
            if (director == null) director = rig.gameObject.AddComponent<StoryCameraDirector>();
            break;
        }
        if (director == null) return false;

        shot.player = player;
        if (!director.TryPlay(shot)) return false;
        interaction = owner;
        Current = this;
        if (inspectionLight != null) inspectionLight.enabled = true;
        viewCamera = Camera.main;
        var inventory = player.GetComponent<KeyInventory>();
        keyFound = inventory != null && inventory.HasKey(KeyInventory.MorgueKeyId);
        returning = false;
        previousCursorVisible = Cursor.visible;
        previousCursorLock = Cursor.lockState;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        return true;
    }

    internal void ConfirmSearch()
    {
        if (Current != this || searching || keyFound || concealedKey == null || viewCamera == null)
            return;
        if (!hand.Build(transform)) return;
        originalCameraPosition = shot.cameraAnchor.position;
        originalFocusPosition = shot.subject.position;
        movedCamera = true;
        searchSoundPlayed = false;
        if (searchAudio == null)
            searchAudio = MechanismAudio.Create(transform, "Morgue search audio", headHotspot.position, 4f);
        if (searchSound == null) searchSound = Resources.Load<AudioClip>("AreaAudio/MorgueSearchFoley");
        if (keyClink == null) keyClink = Resources.Load<AudioClip>("AreaAudio/MorgueKeyClink");
        searchAudio.transform.position = headHotspot.position;
        searchAt = Time.time;
        searching = true;
        Cursor.visible = false;
        interaction.SetInspectionHint("");
        AnimateSearch(0f);
    }

    private void AnimateSearch(float time)
    {
        float lowerAt = ReachSeconds + SearchSeconds + WithdrawSeconds + DisplaySeconds;
        float push = time < ReachSeconds
            ? Mathf.SmoothStep(0, 1, time / ReachSeconds)
            : 1f - Mathf.SmoothStep(0, 1, Mathf.Clamp01((time - lowerAt) / LowerSeconds));
        Vector3 head = headHotspot.position;
        Vector3 closeCamera = head + (originalCameraPosition - head).normalized * .51f;
        Vector3 closeFocus = head + Vector3.up * .12f + Vector3.back * .035f;
        shot.cameraAnchor.position = Vector3.Lerp(originalCameraPosition, closeCamera, push);
        shot.subject.position = Vector3.Lerp(originalFocusPosition, closeFocus, push);

        Vector3 elbow = viewCamera.ViewportToWorldPoint(new Vector3(.73f, -.10f, .41f));
        Vector3 low = viewCamera.ViewportToWorldPoint(new Vector3(.64f, -.22f, .40f));
        Vector3 raised = viewCamera.ViewportToWorldPoint(new Vector3(.61f, .18f, .43f));
        Vector3 reachDirection = (headHotspot.position - elbow).normalized;
        Vector3 inside = headHotspot.position - reachDirection * .087f - Vector3.up * .035f;
        Quaternion reachRotation = Quaternion.LookRotation(reachDirection, -viewCamera.transform.up);
        Quaternion displayRotation = Quaternion.LookRotation(
            (raised - elbow).normalized, viewCamera.transform.up);

        if (time < ReachSeconds)
        {
            float progress = Mathf.SmoothStep(0, 1, time / ReachSeconds);
            hand.Wrist.SetPositionAndRotation(Vector3.Lerp(low, inside, progress), reachRotation);
            return;
        }

        float searchingFor = time - ReachSeconds;
        if (searchingFor < SearchSeconds)
        {
            if (!searchSoundPlayed)
            {
                searchSoundPlayed = true;
                MechanismAudio.Play(searchAudio, searchSound, .48f);
            }
            Vector3 movement = viewCamera.transform.right * (.012f * Mathf.Sin(searchingFor * 8f));
            movement += reachDirection * (.012f * Mathf.Sin(searchingFor * 10f));
            hand.Wrist.SetPositionAndRotation(inside + movement,
                reachRotation * Quaternion.Euler(0, 0, Mathf.Sin(searchingFor * 7f) * 8f));
            return;
        }

        float withdrawingFor = searchingFor - SearchSeconds;
        if (carriedKey == null)
        {
            if (searchAudio != null) searchAudio.Stop();
            AttachKey();
        }
        if (withdrawingFor < WithdrawSeconds)
        {
            float progress = Mathf.SmoothStep(0, 1, withdrawingFor / WithdrawSeconds);
            hand.Wrist.SetPositionAndRotation(Vector3.Lerp(inside, raised, progress),
                Quaternion.Slerp(reachRotation, displayRotation, progress));
            return;
        }

        if (!keyFound) TakeKey();
        float loweringFor = withdrawingFor - WithdrawSeconds - DisplaySeconds;
        if (loweringFor < 0)
        {
            hand.Wrist.SetPositionAndRotation(raised, displayRotation);
            return;
        }

        hand.Wrist.SetPositionAndRotation(Vector3.Lerp(raised, low, Mathf.SmoothStep(0, 1, loweringFor / LowerSeconds)),
            displayRotation);
        if (loweringFor >= LowerSeconds) FinishSearch();
    }

    private void AttachKey()
    {
        var copy = Instantiate(concealedKey.gameObject, hand.Wrist);
        copy.name = "Key in the officer's hand";
        carriedKey = copy.transform;
        carriedKey.localScale = concealedKey.lossyScale;
        carriedKey.localPosition = new Vector3(-.023f, .025f, .112f);
        carriedKey.localRotation = Quaternion.Euler(74f, 13f, 14f);
        copy.SetActive(true);
    }

    private void TakeKey()
    {
        var inventory = shot.player.GetComponent<KeyInventory>();
        if (inventory == null) inventory = shot.player.gameObject.AddComponent<KeyInventory>();
        inventory.AddKey(KeyInventory.MorgueKeyId);
        keyFound = true;
        if (searchAudio != null)
        {
            searchAudio.transform.position = carriedKey != null ? carriedKey.position : headHotspot.position;
            MechanismAudio.Play(searchAudio, keyClink, .48f);
        }
        interaction.SetInspectionHint("鍵を手に入れた。");
    }

    private void FinishSearch()
    {
        searching = false;
        if (searchAudio != null) searchAudio.Stop();
        if (movedCamera)
        {
            shot.cameraAnchor.position = originalCameraPosition;
            shot.subject.position = originalFocusPosition;
            movedCamera = false;
        }
        hand.Release();
        carriedKey = null;
        Cursor.visible = true;
    }

    private void Update()
    {
        if (Current != this || returning || interaction == null || PlayerItemInteraction.BlocksPlayer ||
            PlayerItemInteraction.ConsumedInput) return;
        if (director == null || director.Phase != StoryCameraDirector.ShotPhase.Hold) return;
        if (searching) { AnimateSearch(Time.time - searchAt); return; }

        if (Input.GetKeyDown(KeyCode.Escape) || GamepadControls.Back || GamepadControls.Pause)
        {
            returning = true;
            interaction.SetInspectionHint("");
            director.CancelShot();
            return;
        }

        bool controller = GamepadControls.UsingPad;
        bool overHead = controller || PointsAtHead(Camera.main);
        if (keyFound) interaction.SetInspectionHint(controller ? "鍵を手に入れた。    B  戻る" : "鍵を手に入れた。    Esc  戻る");
        else if (overHead) interaction.SetInspectionHint(controller ? "A  頭を調べる    B  戻る" : "クリック  頭を調べる");
        else interaction.SetInspectionHint("Esc  戻る");

        if (!keyFound && overHead && (Input.GetMouseButtonDown(0) || GamepadControls.Accept))
            interaction.TryConfirmMorgueSearch(this);
    }

    private bool PointsAtHead(Camera camera)
    {
        if (camera == null) return false;
        Ray ray = camera.ScreenPointToRay(Input.mousePosition);
        float depth = Vector3.Dot(headHotspot.position - ray.origin, ray.direction);
        return depth > 0f && (ray.GetPoint(depth) - headHotspot.position).sqrMagnitude <= hotspotRadius * hotspotRadius;
    }

    private void EndView()
    {
        if (Current != this) return;
        if (interaction != null)
        {
            interaction.Close();
            interaction.SetInspectionHint("");
        }
        FinishSearch();
        Current = null;
        if (inspectionLight != null) inspectionLight.enabled = false;
        Cursor.lockState = previousCursorLock;
        Cursor.visible = previousCursorVisible;
        interaction = null;
    }
}
