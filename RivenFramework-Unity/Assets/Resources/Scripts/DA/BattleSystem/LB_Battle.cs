using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using RivenFramework;
using UnityEngine;

public class LB_Battle : MonoBehaviour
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
    #endregion


    #region=======================================( Functions )=======================================================//

    /*-----[ Mono Functions ]-----------------------------------------------------------------------------------------*/
    private IEnumerator Start()
    {
        battleManager = GameInstance.Get<GI_BattleManager>();
        partyManager = GameInstance.Get<GI_PartyManager>();

        SpawnParties();

        battleManager.OnBattleStarted += HandleBattleStarted;
        battleManager.OnPhaseChanged += _ => Refresh();
        battleManager.OnActiveMemberChanged += _ => Refresh();
        battleManager.OnExecutionStepStarted += HandleStepStarted;
        battleManager.OnExecutionStepFinished += HandleStepFinished;

        yield return null;
        battleManager.StartBattle();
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

    private void HandleStepStarted(BattleActionSelection _selection)
    {
        if (_selection.type != BattleActionType.Item) return;
        var index = partyManager.currentParty.IndexOf(_selection.member);
        if (index >= 0 && index < spawnedParty.Count) AnimatorOf(spawnedParty[index])?.PlayOneShot("BattleUseItem");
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

    /*-----[ External Functions ]-------------------------------------------------------------------------------------*/
    public Vector3 HomePositionOf(Pawn _pawn)
    {
        return homePositions.TryGetValue(_pawn, out var home) ? home : _pawn.transform.position;
    }
    #endregion
}