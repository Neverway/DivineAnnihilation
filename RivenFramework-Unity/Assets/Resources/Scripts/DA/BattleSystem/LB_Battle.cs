using System.Collections.Generic;
using RivenFramework;
using UnityEngine;

public class LB_Battle : MonoBehaviour
{
    #region========================================( Variables )======================================================//
    /*-----[ Inspector Variables ]------------------------------------------------------------------------------------*/
    [SerializeField] private Transform[] partySpawnPoints;
    [SerializeField] private Transform[] enemySpawnPoints;
    [SerializeField] private List<Pawn> enemyPrefabs;

    /*-----[ External Variables ]-------------------------------------------------------------------------------------*/
    public IReadOnlyList<TDPawn> SpawnedParty => spawnedParty;
    public IReadOnlyList<Pawn> SpawnedEnemies => spawnedEnemies;

    /*-----[ Internal Variables ]-------------------------------------------------------------------------------------*/
    private readonly List<TDPawn> spawnedParty = new();
    private readonly List<Pawn> spawnedEnemies = new();
    #endregion


    #region=======================================( Functions )=======================================================//

    /*-----[ Mono Functions ]-----------------------------------------------------------------------------------------*/
    private void Start()
    {
        SpawnParties();
    }

    /*-----[ Internal Functions ]-------------------------------------------------------------------------------------*/
    private void SpawnParties()
    {
        var partyManager = GameInstance.Get<GI_PartyManager>();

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
        }

        for (var index = 0; index < enemyPrefabs.Count; index++)
        {
            if (index >= enemySpawnPoints.Length)
            {
                Debug.LogWarning($"LB_Battle: Not enough enemy spawn points for {enemyPrefabs.Count} enemies");
                break;
            }

            var spawnPoint = enemySpawnPoints[index];
            spawnedEnemies.Add(Instantiate(enemyPrefabs[index], spawnPoint.position, spawnPoint.rotation));
        }
        GameInstance.Get<GI_BattleManager>().SetCombatants(spawnedParty, spawnedEnemies);
    }

    /*-----[ External Functions ]-------------------------------------------------------------------------------------*/

    #endregion
}