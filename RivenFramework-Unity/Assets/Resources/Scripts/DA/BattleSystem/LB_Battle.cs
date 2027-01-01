using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using RivenFramework;
using UnityEngine;

public class LB_Battle : MonoBehaviour, IBattlePresenter
{
    #region========================================( Variables )======================================================//
    /*-----[ Inspector Variables ]------------------------------------------------------------------------------------*/
    [SerializeField] private Transform[] partySpawnPoints;
    [SerializeField] private Transform[] enemySpawnPoints;
    [SerializeField] private List<Pawn> enemyPrefabs;
    [SerializeField] private BattleHitNumbers hitNumbers;
    
    [Header("Guarding")]
    [SerializeField] private float guardDistance = 1.3f;
    [SerializeField] private float guardSpacing = 1.0f;
    [SerializeField] private float slideDuration = 0.25f;
    
    [Header("Perspective Stuffs")]
    [Tooltip("This sprite renderer fades in to hide the party view of the battle scene")]
    [SerializeField] private SpriteRenderer perspectiveViewBackgroundBlocker;
    [Tooltip("This is the sprite renderer that copies the animation frame of the current attacker character in the perspective view")]
    [SerializeField] private SpriteRenderer attackerSpriteProxy;
    [Tooltip("This is the sprite renderer that copies the animation frame of the current target character in the perspective view")]
    [SerializeField] private SpriteRenderer targetSpriteProxy;
    [Tooltip("Where the microgame prefabs spawn")]
    [SerializeField] private Transform microGameAnchor;
    
    [Header("Perspective Timing")]
    [SerializeField] private float perspectiveFadeDuration = 0.25f;
    [SerializeField] private float perspectiveSlideDuration = 0.3f;
    [Tooltip("How far off screen the proxies slide")]
    [SerializeField] private float perspectiveSlideDistance = 14f;
    [Tooltip("Which way the attacker faces in the perspective view")]
    [SerializeField] private Vector2 attackerFacing = Vector2.up;
    [Tooltip("Which way the target faces in the perspective view")]
    [SerializeField] private Vector2 targetFacing = Vector2.down;
    
    [Header("Zone")]
    [Tooltip("The box the targeted character is dragged into during the enemy's turn")]
    [SerializeField] private BattleZone zone;
    [Tooltip("How long the target takes to slide into the zone")]
    [SerializeField] private float zoneEnterDuration = 0.35f;
    
    [Header("Battle Script")]
    [Tooltip("The prefab for this fight")]
    [SerializeField] private BattleScript battleScriptPrefab;
    private BattleScript battleScript;

    /*-----[ External Variables ]-------------------------------------------------------------------------------------*/
    public IReadOnlyList<TDPawn> SpawnedParty => spawnedParty;
    public IReadOnlyList<Pawn> SpawnedEnemies => spawnedEnemies;

    /*-----[ Internal Variables ]-------------------------------------------------------------------------------------*/
    private readonly List<TDPawn> spawnedParty = new();
    private readonly List<Pawn> spawnedEnemies = new();
    private readonly Dictionary<Pawn, Vector3> homePositions = new();
    private readonly Dictionary<Pawn, Vector3> slideTargets = new();
    private float partyFront = 1f;
    private GI_BattleManager battleManager;
    private GI_PartyManager partyManager;
    private bool hasPerspectiveView;
    private bool perspectiveShown;
    private Pawn attackerPawn;
    private Pawn targetPawn;
    private SpriteRenderer attackerSource;
    private SpriteRenderer targetSource;
    private Vector3 attackerProxyRest;
    private Vector3 targetProxyRest;
    
    private readonly Dictionary<Pawn, DisabledColliders> disabledColliders = new();
    #endregion


    #region=======================================( Functions )=======================================================//

    /*-----[ Mono Functions ]-----------------------------------------------------------------------------------------*/
    private IEnumerator Start()
    {
        battleManager = GameInstance.Get<GI_BattleManager>();
        partyManager = GameInstance.Get<GI_PartyManager>();

        SpawnParties();
        SetUpPerspectiveView();
        
        if (battleScriptPrefab)
        {
            battleScript = Instantiate(battleScriptPrefab);
            battleManager.battleScript = battleScript;
        }

        battleManager.presenter = this;
        battleManager.OnBattleStarted += HandleBattleStarted;
        battleManager.OnPhaseChanged += HandlePhaseChanged;
        battleManager.OnActiveMemberChanged += HandleActiveMemberChanged;
        battleManager.OnExecutionStepStarted += HandleStepStarted;
        battleManager.OnMicroGameFinished += HandleMicroGameFinished;
        battleManager.OnExecutionStepFinished += HandleStepFinished;

        yield return null;
        battleManager.StartBattle();
    }

    private void OnDestroy()
    {
        if (battleManager == null) return;
        if (ReferenceEquals(battleManager.presenter, this)) battleManager.presenter = null;
        if (battleManager.battleScript == battleScript) battleManager.battleScript = null;
        if (battleScript) Destroy(battleScript.gameObject);
        battleManager.OnBattleStarted -= HandleBattleStarted;
        battleManager.OnPhaseChanged -= HandlePhaseChanged;
        battleManager.OnActiveMemberChanged -= HandleActiveMemberChanged;
        battleManager.OnExecutionStepStarted -= HandleStepStarted;
        battleManager.OnMicroGameFinished -= HandleMicroGameFinished;
        battleManager.OnExecutionStepFinished -= HandleStepFinished;
    }
    
    private void LateUpdate()
    {
        CopyFrame(attackerSource, attackerSpriteProxy);
        CopyFrame(targetSource, targetSpriteProxy);
    }

    /*-----[ Internal Functions ]-------------------------------------------------------------------------------------*/
    private void SpawnParties()
    {
        partyFront = AverageX(enemySpawnPoints) >= AverageX(partySpawnPoints) ? 1f : -1f;

        for (var index = 0; index < partyManager.Count; index++)
        {
            if (index >= partySpawnPoints.Length)
            {
                Debug.LogWarning($"LB_Battle: Not enough party spawn points for {partyManager.Count} party members");
                break;
            }

            var member = partyManager.Get(index);
            var spawnPoint = partySpawnPoints[index];
            var pawn = Instantiate(member.prefab, spawnPoint.position, spawnPoint.rotation);
            pawn.BindToPartyMember(member);
            spawnedParty.Add(pawn);
            RegisterCombatant(pawn, spawnPoint.position, partyFront);
        }

        for (var index = 0; index < enemyPrefabs.Count; index++)
        {
            if (index >= enemySpawnPoints.Length)
            {
                Debug.LogWarning($"LB_Battle: Not enough enemy spawn points for {enemyPrefabs.Count} enemies");
                break;
            }

            var spawnPoint = enemySpawnPoints[index];
            var enemy = Instantiate(enemyPrefabs[index], spawnPoint.position, spawnPoint.rotation);
            spawnedEnemies.Add(enemy);
            RegisterCombatant(enemy, spawnPoint.position, -partyFront);
        }

        battleManager.SetCombatants(spawnedParty, spawnedEnemies);
    }

    private void RegisterCombatant(Pawn _pawn, Vector3 _home, float _facing)
    {
        homePositions[_pawn] = _home;
        slideTargets[_pawn] = _home;
        if (_pawn.TryGetComponent(out Rigidbody body)) body.isKinematic = true;
        if (_pawn.TryGetComponent(out TDPawn_PlayerControl control)) control.enabled = false;
        AnimatorOf(_pawn)?.SetFacing(_facing);
        if (hitNumbers) hitNumbers.Watch(_pawn);
    }

    private void HandleBattleStarted()
    {
        foreach (var pawn in Combatants())
        {
            AnimatorOf(pawn)?.SetPose(BattlePose.Stance);
            AnimatorOf(pawn)?.SetFacing(FrontOf(pawn));
        }
    }
    
    private void HandlePhaseChanged(BattlePhase _phase)
    {
        Refresh();
    }

    private void HandleActiveMemberChanged(int _index)
    {
        Refresh();
    }

    private void HandleStepStarted(BattleActionSelection _selection)
    {
        if (_selection.type != BattleActionType.Item) return;
        var index = partyManager.currentParty.IndexOf(_selection.member);
        if (index >= 0 && index < spawnedParty.Count) AnimatorOf(spawnedParty[index])?.PlayOneShot("BattleUseItem");
    }
    
    private void HandleMicroGameFinished(BattleActionSelection _selection, MicroGameResult _result)
    {
        if (hitNumbers) hitNumbers.ShowGrade(_selection.target, _result.grade);
    }

    private void HandleStepFinished(BattleActionSelection _selection, bool _performed)
    {
        var index = partyManager.currentParty.IndexOf(_selection.member);
        if (index >= 0 && index < spawnedParty.Count) AnimatorOf(spawnedParty[index])?.SetPose(BattlePose.Stance);
    }

    private void Refresh()
    {
        for (var i = 0; i < spawnedParty.Count; i++)
        {
            var selection = SelectionFor(partyManager.Get(i));

            BattlePose pose;
            if (battleManager.phase == BattlePhase.Battlefield) pose = BattlePose.Stance;
            else if (i == battleManager.activeMemberIndex) pose = BattlePose.Think;
            else if (selection != null) pose = PoseFor(selection.type);
            else pose = BattlePose.Stance;
            AnimatorOf(spawnedParty[i])?.SetPose(pose);
        }

        RefreshGuardPositions();
    }

    private void RefreshGuardPositions()
    {
        var guardsPerRoot = new Dictionary<Pawn, int>();

        for (var i = 0; i < spawnedParty.Count; i++)
        {
            var pawn = spawnedParty[i];
            if (zone != null && zone.IsOccupied(pawn)) continue;
            var root = battleManager.GetGuardRoot(pawn);
            var destination = homePositions[pawn];
            var facing = partyFront;

            if (root != pawn)
            {
                guardsPerRoot.TryGetValue(root, out var slot);
                guardsPerRoot[root] = slot + 1;

                var front = FrontOf(root);
                destination = homePositions[root] + Vector3.right * (front * (guardDistance + slot * guardSpacing));
                facing = front;
            }

            SlideTo(pawn, destination);
            AnimatorOf(pawn)?.SetFacing(facing);
        }
    }

    private void SlideTo(Pawn _pawn, Vector3 _destination)
    {
        if ((slideTargets[_pawn] - _destination).sqrMagnitude < 0.0001f) return;
        slideTargets[_pawn] = _destination;
        _pawn.transform.DOKill();
        _pawn.transform.DOMove(_destination, slideDuration).SetEase(Ease.OutCubic).SetLink(_pawn.gameObject);
    }

    private BattleActionSelection SelectionFor(PartyMember _member)
    {
        foreach (var selection in battleManager.Selections)
            if (selection.member == _member) return selection;
        return null;
    }

    private static BattlePose PoseFor(BattleActionType _type)
    {
        switch (_type)
        {
            case BattleActionType.Defend: return BattlePose.Defend;
            case BattleActionType.Item: return BattlePose.Item;
            default: return BattlePose.Attack;
        }
    }

    private float FrontOf(Pawn _pawn) => spawnedParty.Contains(_pawn as TDPawn) ? partyFront : -partyFront;

    private static TDPawn_BattleAnimator AnimatorOf(Pawn _pawn)
    {
        return _pawn != null && _pawn.TryGetComponent(out TDPawn_BattleAnimator anim) ? anim : null;
    }

    private IEnumerable<Pawn> Combatants()
    {
        foreach (var pawn in spawnedParty) yield return pawn;
        foreach (var pawn in spawnedEnemies) yield return pawn;
    }

    private static float AverageX(Transform[] _points)
    {
        if (_points.Length == 0) return 0f;
        var total = 0f;
        foreach (var point in _points) total += point.position.x;
        return total / _points.Length;
    }
    
    private void SetUpPerspectiveView()
    {
        hasPerspectiveView = perspectiveViewBackgroundBlocker && attackerSpriteProxy && targetSpriteProxy;
        if (!hasPerspectiveView)
        {
            Debug.LogWarning("LB_Battle: The perspective view references aren't all assigned");
            return;
        }

        attackerProxyRest = attackerSpriteProxy.transform.position;
        targetProxyRest = targetSpriteProxy.transform.position;
        SetAlpha(perspectiveViewBackgroundBlocker, 0f);
        SetAlpha(attackerSpriteProxy, 0f);
        SetAlpha(targetSpriteProxy, 0f);
    }

    public IEnumerator ShowPerspective(Pawn _attacker, Pawn _target)
    {
        if (!hasPerspectiveView || AnimatorOf(_attacker) == null || AnimatorOf(_target) == null) yield break;

        if (!perspectiveShown)
        {
            perspectiveShown = true;
            BindAttacker(_attacker);
            BindTarget(_target);
            attackerSpriteProxy.transform.position = attackerProxyRest;
            targetSpriteProxy.transform.position = targetProxyRest;
            yield return null;

            var fadeIn = DOTween.Sequence().SetLink(gameObject)
                .Append(FadeSprite(perspectiveViewBackgroundBlocker, 1f, perspectiveFadeDuration))
                .Append(FadeSprite(attackerSpriteProxy, 1f, perspectiveFadeDuration * 0.6f))
                .Join(FadeSprite(targetSpriteProxy, 1f, perspectiveFadeDuration * 0.6f));
            yield return fadeIn.WaitForCompletion();
            yield break;
        }

        var sameTarget = _target == targetPawn;
        var offLeft = Vector3.left * perspectiveSlideDistance;
        var offRight = Vector3.right * perspectiveSlideDistance;

        var slideOut = DOTween.Sequence().SetLink(gameObject)
            .Insert(0f, attackerSpriteProxy.transform.DOMove(attackerProxyRest + offLeft, perspectiveSlideDuration).SetEase(Ease.InCubic));
        if (!sameTarget)
            slideOut.Insert(0f, targetSpriteProxy.transform.DOMove(targetProxyRest + offLeft, perspectiveSlideDuration).SetEase(Ease.InCubic));
        yield return slideOut.WaitForCompletion();

        BindAttacker(_attacker);
        attackerSpriteProxy.transform.position = attackerProxyRest + offRight;
        if (!sameTarget)
        {
            BindTarget(_target);
            targetSpriteProxy.transform.position = targetProxyRest + offRight;
        }
        yield return null;

        var slideIn = DOTween.Sequence().SetLink(gameObject)
            .Insert(0f, attackerSpriteProxy.transform.DOMove(attackerProxyRest, perspectiveSlideDuration).SetEase(Ease.OutCubic));
        if (!sameTarget)
            slideIn.Insert(0f, targetSpriteProxy.transform.DOMove(targetProxyRest, perspectiveSlideDuration).SetEase(Ease.OutCubic));
        yield return slideIn.WaitForCompletion();
    }

    public IEnumerator HidePerspective()
    {
        if (!hasPerspectiveView || !perspectiveShown) yield break;
        perspectiveShown = false;

        attackerSource = null;
        targetSource = null;
        ClearHitNumberAnchors();
        attackerPawn = null;
        targetPawn = null;
        RestoreFacings();

        var fadeOut = DOTween.Sequence().SetLink(gameObject)
            .Insert(0f, FadeSprite(attackerSpriteProxy, 0f, perspectiveFadeDuration))
            .Insert(0f, FadeSprite(targetSpriteProxy, 0f, perspectiveFadeDuration))
            .Insert(0f, FadeSprite(perspectiveViewBackgroundBlocker, 0f, perspectiveFadeDuration));
        yield return fadeOut.WaitForCompletion();
    }

    private void BindAttacker(Pawn _pawn)
    {
        var anim = AnimatorOf(_pawn);
        if (hitNumbers && attackerPawn != null && attackerPawn != _pawn) hitNumbers.ClearAnchor(attackerPawn);
        attackerPawn = _pawn;
        attackerSource = anim.Sprite;
        anim.SetFacingDirection(attackerFacing);
        anim.SetPose(BattlePose.Attack);
        CopyFrame(attackerSource, attackerSpriteProxy);
        if (hitNumbers) hitNumbers.SetAnchor(_pawn, attackerSpriteProxy.transform);
    }

    private void BindTarget(Pawn _pawn)
    {
        var anim = AnimatorOf(_pawn);
        if (hitNumbers && targetPawn != null) hitNumbers.ClearAnchor(targetPawn);
        targetPawn = _pawn;
        targetSource = anim.Sprite;
        anim.SetFacingDirection(targetFacing);
        CopyFrame(targetSource, targetSpriteProxy);
        if (hitNumbers) hitNumbers.SetAnchor(_pawn, targetSpriteProxy.transform);
    }

    private void RestoreFacings()
    {
        foreach (var enemy in spawnedEnemies) AnimatorOf(enemy)?.SetFacing(FrontOf(enemy));
        RefreshGuardPositions();
    }

    private void ClearHitNumberAnchors()
    {
        if (!hitNumbers) return;
        if (attackerPawn != null) hitNumbers.ClearAnchor(attackerPawn);
        if (targetPawn != null) hitNumbers.ClearAnchor(targetPawn);
    }

    private static void CopyFrame(SpriteRenderer _from, SpriteRenderer _to)
    {
        if (_from == null || _to == null) return;
        _to.sprite = _from.sprite;
        _to.flipX = _from.flipX;
    }

    private static void SetAlpha(SpriteRenderer _renderer, float _alpha)
    {
        var color = _renderer.color;
        color.a = _alpha;
        _renderer.color = color;
    }

    private static Tween FadeSprite(SpriteRenderer _renderer, float _alpha, float _duration)
    {
        return DOTween.ToAlpha(() => _renderer.color, color => _renderer.color = color, _alpha, _duration);
    }
    
    private void SetHittable(Pawn _pawn, bool _hittable)
    {
        if (_pawn == null) return;

        if (_hittable)
        {
            if (!disabledColliders.TryGetValue(_pawn, out var disabled)) return;
            foreach (var collider in disabled.solid) if (collider) collider.enabled = true;
            foreach (var collider in disabled.flat) if (collider) collider.enabled = true;
            disabledColliders.Remove(_pawn);
            return;
        }

        if (disabledColliders.ContainsKey(_pawn)) return;
        var record = new DisabledColliders();
        foreach (var collider in _pawn.GetComponentsInChildren<Collider>())
            if (collider.enabled) { collider.enabled = false; record.solid.Add(collider); }
        foreach (var collider in _pawn.GetComponentsInChildren<Collider2D>())
            if (collider.enabled) { collider.enabled = false; record.flat.Add(collider); }
        disabledColliders[_pawn] = record;
    }

    /*-----[ External Functions ]-------------------------------------------------------------------------------------*/
    public Vector3 HomePositionOf(Pawn _pawn)
    {
        return homePositions.TryGetValue(_pawn, out var home) ? home : _pawn.transform.position;
    }
    
    public Transform MicroGameAnchor
    {
        get { return microGameAnchor; }
    }
    
    public BattleZone Zone
    {
        get { return zone; }
    }

    public Transform AttackerView
    {
        get { return attackerSpriteProxy ? attackerSpriteProxy.transform : null; }
    }

    public Transform TargetView
    {
        get { return targetSpriteProxy ? targetSpriteProxy.transform : null; }
    }
    
    public IEnumerator EnterZone(Pawn _pawn)
    {
        if (hitNumbers) hitNumbers.ClearAllAnchors();
        if (zone == null || _pawn == null) yield break;
        
        foreach (var member in spawnedParty) SetHittable(member, false);

        yield return zone.Open();

        var spawn = zone.SpawnPosition;
        var destination = new Vector3(spawn.x, spawn.y, _pawn.transform.position.z);
        slideTargets[_pawn] = destination;
        _pawn.transform.DOKill();
        yield return _pawn.transform.DOMove(destination, zoneEnterDuration).SetEase(Ease.OutCubic).SetLink(_pawn.gameObject).WaitForCompletion();

        AnimatorOf(_pawn)?.SetPose(BattlePose.Stance);
        SetHittable(_pawn, true);
        zone.Occupy(_pawn);
    }

    public IEnumerator ExitZone(Pawn _pawn)
    {
        if (zone == null || _pawn == null) yield break;

        SetHittable(_pawn, false);
        zone.Release(_pawn);
        RefreshGuardPositions();
        yield return new WaitForSeconds(slideDuration);
        yield return zone.Close();
        
        foreach (var member in spawnedParty) SetHittable(member, true);
    }
    
    private class DisabledColliders
    {
        public readonly List<Collider> solid = new();
        public readonly List<Collider2D> flat = new();
    }

    #endregion
}