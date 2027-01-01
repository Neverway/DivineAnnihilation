//==========================================( Neverway 2027 )=========================================================//
// Author
//  Liz M.
//
// Description
//  Debug view of the relationship ledger. F9 toggles it. Every value, with -5 / +5 buttons for testing tiers
//====================================================================================================================//
using System.Collections.Generic;
using RivenFramework;
using UnityEngine;

public class ConductDebugOverlay : MonoBehaviour
{
    [SerializeField] private bool visible;
    [SerializeField, Range(1f, 4f)] private float guiScale = 2f;
    private GI_ConductManager conduct;
    private GI_PartyManager party;
    private Vector2 scroll;
    private string filter = "";

    private void Update()
    {
#if ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyDown(KeyCode.F9)) visible = !visible;
#elif ENABLE_INPUT_SYSTEM
        var keyboard = UnityEngine.InputSystem.Keyboard.current;
        if (keyboard != null && keyboard.f9Key.wasPressedThisFrame) visible = !visible;
#endif
    }

        private void OnGUI()
    {
        if (!visible) return;
        if (!conduct) conduct = GameInstance.Get<GI_ConductManager>();
        if (!party) party = GameInstance.Get<GI_PartyManager>();
        if (!conduct || !party) return;

        var oldMatrix = GUI.matrix;
        GUI.matrix = Matrix4x4.Scale(new Vector3(guiScale, guiScale, 1f));
        var width = Screen.width / guiScale;
        var height = Screen.height / guiScale;

        GUILayout.BeginArea(new Rect(10, 10, width - 20, height - 20), GUI.skin.box);
        GUILayout.Label("Conduct ledger");

        foreach (var member in party.currentParty)
            GUILayout.Label($"{member.DisplayName}   trust {conduct.Trust(member.characterId):0.#}   tier {conduct.Tier(member.characterId)}   withholding SP: {member.withholdingSP}");

        GUILayout.Space(6);
        GUILayout.BeginHorizontal();
        GUILayout.Label("Filter", GUILayout.Width(40));
        filter = GUILayout.TextField(filter);
        GUILayout.EndHorizontal();

        scroll = GUILayout.BeginScrollView(scroll);
        var rows = new List<KeyValuePair<string, float>>(conduct.ledger.All);
        rows.Sort((a, b) => string.CompareOrdinal(a.Key, b.Key));
        foreach (var row in rows)
        {
            if (filter.Length > 0 && !row.Key.Contains(filter)) continue;
            var parts = row.Key.Split('|');
            GUILayout.BeginHorizontal();
            GUILayout.Label(parts[0] + "  " + parts[1] + "  " + parts[2], GUILayout.Width(360));
            GUILayout.Label(row.Value.ToString("0.##"), GUILayout.Width(50));
            if (GUILayout.Button("-5", GUILayout.Width(36))) { conduct.ledger.Add(parts[0], parts[1], parts[2], -5f); conduct.Refresh(); }
            if (GUILayout.Button("+5", GUILayout.Width(36))) { conduct.ledger.Add(parts[0], parts[1], parts[2], 5f); conduct.Refresh(); }
            GUILayout.EndHorizontal();
        }
        GUILayout.EndScrollView();
        GUILayout.EndArea();

        GUI.matrix = oldMatrix;
    }
}