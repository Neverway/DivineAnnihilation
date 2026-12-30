//==========================================( Neverway 2027 )=========================================================//
// Author
//  Liz M.
//
// Contributors
//
//
// Description
//====================================================================================================================//

using System.Collections.Generic;
using System.Linq;
using RivenFramework;
using UnityEditor;
using UnityEngine;

    public class BattleSequenceWindow : EditorWindow
    {
        #region====================================( Variables )======================================================//
        #region----------------( Layout )-----------------------------------------------------------------------------//
        private const float NodeWidth = 200f;
        private const float NodeHeight = 66f;
        private const float GapX = 80f;
        private const float GapY = 14f;
        private const float LanePadding = 16f;
        private const float GutterWidth = 96f;
        private const float ToolbarHeight = 22f;
        private const float FooterHeight = 38f;
        #endregion

        #region----------------( Settings )---------------------------------------------------------------------------//
        [SerializeField] private BattleScript pinned;
        [SerializeField] private bool followSelection = true;
        [SerializeField] private bool followProgress = true;
        [SerializeField] private Vector2 pan = new Vector2(0f, 12f);
        #endregion

        #region----------------( Internal )---------------------------------------------------------------------------//
        private class MapLayout
        {
            public readonly Dictionary<BattleNode, Rect> rects = new();
            public readonly Dictionary<BattleNode, int> columns = new();
            public readonly List<(string name, float top, float height)> lanes = new();
        }

        private BattleScript current;
        private bool isLive;
        private bool dragging;
        private GUIStyle titleStyle, smallStyle, laneStyle, tagStyle;
        #endregion
        #endregion

        #region====================================( Functions )======================================================//
        #region----------------( Opening )----------------------------------------------------------------------------//
        [MenuItem("Neverway/Battle Sequence Map")]
        public static void OpenWindow()
        {
            var window = GetWindow<BattleSequenceWindow>("Battle Sequence");
            window.minSize = new Vector2(420, 220);
            window.Show();
        }

        public static void Open(BattleScript _script)
        {
            OpenWindow();
            var window = GetWindow<BattleSequenceWindow>();
            window.pinned = _script;
            window.followSelection = false;
            window.Repaint();
        }
        #endregion

        #region----------------( Window events )----------------------------------------------------------------------//
        private void OnInspectorUpdate()
        {
            if (!Application.isPlaying)
            {
                var script = ResolveTarget(out _);
                if (script != null) script.RebuildSequence();
            }
            Repaint();
        }

        private void OnSelectionChange()
        {
            Repaint();
        }

        private void OnGUI()
        {
            EnsureStyles();

            current = ResolveTarget(out isLive);
            DrawToolbar();

            var area = new Rect(0f, ToolbarHeight, position.width, position.height - ToolbarHeight - FooterHeight);
            HandlePanInput(area);

            if (current == null)
            {
                GUI.Label(area, "Select a battle prefab or press play", EditorStyles.centeredGreyMiniLabel);
            }
            else
            {
                var sequence = current.sequence;
                if (sequence.Nodes.Count == 0)
                    GUI.Label(area, "This fight doesn't declare a sequence yet", EditorStyles.centeredGreyMiniLabel);
                else
                    DrawMap(area, sequence);
            }

            DrawFooter(new Rect(0f, position.height - FooterHeight, position.width, FooterHeight));
        }
        #endregion

        #region----------------( Target )-----------------------------------------------------------------------------//
        private BattleScript ResolveTarget(out bool _live)
        {
            _live = false;

            if (Application.isPlaying)
            {
                try
                {
                    var manager = GameInstance.Get<GI_BattleManager>();
                    if (manager != null && manager.battleScript != null)
                    {
                        _live = true;
                        return manager.battleScript;
                    }
                }
                catch (System.Exception)
                {
                }
            }

            if (followSelection && Selection.activeGameObject != null
                && Selection.activeGameObject.TryGetComponent(out BattleScript selected))
                return selected;

            return pinned;
        }
        #endregion

        #region----------------( Drawing )----------------------------------------------------------------------------//
        private void EnsureStyles()
        {
            if (titleStyle != null) return;

            titleStyle = new GUIStyle(EditorStyles.boldLabel) { clipping = TextClipping.Clip };
            titleStyle.normal.textColor = Color.white;

            smallStyle = new GUIStyle(EditorStyles.miniLabel) { clipping = TextClipping.Clip };
            smallStyle.normal.textColor = new Color(0.78f, 0.78f, 0.82f);

            laneStyle = new GUIStyle(EditorStyles.boldLabel) { alignment = TextAnchor.UpperLeft, clipping = TextClipping.Clip };

            tagStyle = new GUIStyle(EditorStyles.miniBoldLabel) { alignment = TextAnchor.UpperRight };
        }

        private void DrawToolbar()
        {
            GUILayout.BeginArea(new Rect(0f, 0f, position.width, ToolbarHeight));
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);

            using (new EditorGUI.DisabledScope(isLive))
            {
                pinned = (BattleScript)EditorGUILayout.ObjectField(pinned, typeof(BattleScript), true, GUILayout.Width(190f));
                followSelection = GUILayout.Toggle(followSelection, "Follow selection", EditorStyles.toolbarButton);
            }

            followProgress = GUILayout.Toggle(followProgress, "Follow progress", EditorStyles.toolbarButton);
            if (GUILayout.Button("Fit", EditorStyles.toolbarButton, GUILayout.Width(36f)))
            {
                pan = new Vector2(0f, 12f);
                followProgress = false;
            }

            GUILayout.FlexibleSpace();
            GUILayout.Label(isLive ? "LIVE" : "EDITING", EditorStyles.miniBoldLabel);

            EditorGUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        private void DrawFooter(Rect _area)
        {
            EditorGUI.DrawRect(_area, EditorGUIUtility.isProSkin ? new Color(0.16f, 0.16f, 0.16f) : new Color(0.7f, 0.7f, 0.7f));
            if (current == null) return;

            var problems = current.sequence.Validate();
            var line = new Rect(_area.x + 8f, _area.y + 3f, _area.width - 16f, 16f);

            if (problems.Count > 0)
            {
                var previous = GUI.color;
                GUI.color = new Color(1f, 0.45f, 0.4f);
                GUI.Label(line, "Problem: " + string.Join("  |  ", problems), EditorStyles.miniLabel);
                GUI.color = previous;
            }
            else if (isLive)
            {
                GUI.Label(line, $"Round {current.round}   Stage {current.stage}   Outcome: {current.sequence.outcome}", EditorStyles.miniBoldLabel);
            }
            else
            {
                GUI.Label(line, "", EditorStyles.miniLabel);
            }

            line.y += 16f;
            var values = current.state.All.Where(pair => pair.Value != 0).Select(pair => $"{pair.Key}={pair.Value}");
            var text = isLive ? "State: " + (values.Any() ? string.Join("  ", values) : "(empty)") : "";
            GUI.Label(line, text, EditorStyles.miniLabel);
        }

        private MapLayout BuildLayout(BattleSequence _sequence)
        {
            var layout = new MapLayout();
            foreach (var pair in _sequence.ComputeColumns()) layout.columns[pair.Key] = pair.Value;

            var top = 0f;
            foreach (var lane in _sequence.Lanes())
            {
                var inLane = _sequence.Nodes.Where(node => node.lane == lane).ToList();

                var stackSize = new Dictionary<int, int>();
                var placed = new List<(BattleNode node, int column, int row)>();
                foreach (var node in inLane)
                {
                    var column = layout.columns[node];
                    stackSize.TryGetValue(column, out var row);
                    stackSize[column] = row + 1;
                    placed.Add((node, column, row));
                }

                var rows = stackSize.Count > 0 ? stackSize.Values.Max() : 1;
                var height = rows * (NodeHeight + GapY) - GapY + LanePadding * 2f;

                foreach (var (node, column, row) in placed)
                {
                    var x = GutterWidth + 28f + column * (NodeWidth + GapX);
                    var y = top + LanePadding + row * (NodeHeight + GapY);
                    layout.rects[node] = new Rect(x, y, NodeWidth, NodeHeight);
                }

                layout.lanes.Add((lane, top, height));
                top += height;
            }
            return layout;
        }

        private void DrawMap(Rect _area, BattleSequence _sequence)
        {
            var layout = BuildLayout(_sequence);
            if (isLive && followProgress) FollowProgress(_area, _sequence, layout);

            GUI.BeginClip(_area);
            var offset = pan;
            var darkLane = EditorGUIUtility.isProSkin ? new Color(1f, 1f, 1f, 0.04f) : new Color(0f, 0f, 0f, 0.05f);

            for (var index = 0; index < layout.lanes.Count; index++)
            {
                var lane = layout.lanes[index];
                if (index % 2 == 0)
                    EditorGUI.DrawRect(new Rect(0f, lane.top + offset.y, _area.width, lane.height), darkLane);
            }

            foreach (var node in _sequence.Nodes)
            {
                foreach (var id in node.needs)
                {
                    var source = _sequence.Get(id);
                    if (source == null || !layout.rects.ContainsKey(source)) continue;
                    var done = isLive && _sequence.StatusOf(source) == BattleNodeStatus.Complete;
                    DrawArrow(layout.rects[source], layout.rects[node], offset, done);
                }
            }

            var clicked = false;
            foreach (var node in _sequence.Nodes)
            {
                var rect = layout.rects[node];
                rect.position += offset;
                DrawNode(rect, node, _sequence);

                if (Event.current.type == EventType.MouseDown && Event.current.button == 0 && rect.Contains(Event.current.mousePosition))
                    if (node.act != null && !clicked)
                    {
                        EditorGUIUtility.PingObject(node.act);
                        clicked = true;
                    }
            }

            var gutterColor = EditorGUIUtility.isProSkin ? new Color(0.2f, 0.2f, 0.2f) : new Color(0.78f, 0.78f, 0.78f);
            foreach (var lane in layout.lanes)
            {
                var band = new Rect(0f, lane.top + offset.y, GutterWidth, lane.height);
                EditorGUI.DrawRect(band, gutterColor);
                GUI.Label(new Rect(8f, band.y + 8f, GutterWidth - 12f, 20f), lane.name, laneStyle);
            }
            EditorGUI.DrawRect(new Rect(GutterWidth, 0f, 1f, _area.height), new Color(0f, 0f, 0f, 0.4f));

            GUI.EndClip();
        }

        private void DrawArrow(Rect _from, Rect _to, Vector2 _offset, bool _done)
        {
            var start = new Vector3(_from.xMax + _offset.x, _from.center.y + _offset.y);
            var end = new Vector3(_to.xMin + _offset.x, _to.center.y + _offset.y);
            var color = _done ? new Color(0.35f, 0.85f, 0.5f) : new Color(0.55f, 0.55f, 0.6f);
            var pull = Mathf.Max(30f, Mathf.Abs(end.x - start.x) * 0.5f);

            Handles.DrawBezier(start, end, start + Vector3.right * pull, end + Vector3.left * pull, color, null, 3f);

            var previous = Handles.color;
            Handles.color = color;
            Handles.DrawAAConvexPolygon(end, end + new Vector3(-9f, -5f), end + new Vector3(-9f, 5f));
            Handles.color = previous;
        }

        private void DrawNode(Rect _rect, BattleNode _node, BattleSequence _sequence)
        {
            var fill = new Color(0.21f, 0.23f, 0.28f);
            var border = new Color(0.45f, 0.5f, 0.6f);
            var tag = "";
            var borderSize = 1f;

            if (isLive)
            {
                switch (_sequence.StatusOf(_node))
                {
                    case BattleNodeStatus.Locked:
                        fill = new Color(0.16f, 0.16f, 0.18f);
                        border = new Color(0.32f, 0.32f, 0.36f);
                        tag = "LOCKED";
                        break;
                    case BattleNodeStatus.Available:
                        fill = new Color(0.24f, 0.25f, 0.3f);
                        border = new Color(1f, 0.82f, 0.25f);
                        borderSize = 2f;
                        tag = "NOW";
                        break;
                    case BattleNodeStatus.InProgress:
                        fill = new Color(0.32f, 0.24f, 0.14f);
                        border = new Color(1f, 0.55f, 0.15f);
                        borderSize = 2f;
                        tag = "IN PROGRESS";
                        break;
                    case BattleNodeStatus.Complete:
                        fill = new Color(0.13f, 0.3f, 0.2f);
                        border = new Color(0.35f, 0.85f, 0.5f);
                        tag = "DONE";
                        break;
                }
            }

            if (_node.isEnding) borderSize += 1f;
            EditorGUI.DrawRect(_rect, border);
            EditorGUI.DrawRect(new Rect(_rect.x + borderSize, _rect.y + borderSize, _rect.width - borderSize * 2f, _rect.height - borderSize * 2f), fill);

            var title = _node.isEnding ? "END: " + _node.label : _node.label;
            GUI.Label(new Rect(_rect.x + 8f, _rect.y + 5f, _rect.width - 16f, 18f), new GUIContent(title, _node.note), titleStyle);

            if (!string.IsNullOrEmpty(_node.via))
                GUI.Label(new Rect(_rect.x + 8f, _rect.y + 24f, _rect.width - 16f, 16f), "Via: " + _node.via, smallStyle);

            if (tag.Length > 0)
            {
                var previous = tagStyle.normal.textColor;
                tagStyle.normal.textColor = border;
                GUI.Label(new Rect(_rect.x + 8f, _rect.y + _rect.height - 20f, _rect.width - 16f, 14f), tag, tagStyle);
                tagStyle.normal.textColor = previous;
            }

            if (isLive)
            {
                var (value, target) = _sequence.ProgressOf(_node);
                if (target > 1)
                {
                    var bar = new Rect(_rect.x + 8f, _rect.y + _rect.height - 16f, _rect.width * 0.5f, 6f);
                    EditorGUI.DrawRect(bar, new Color(0f, 0f, 0f, 0.5f));
                    EditorGUI.DrawRect(new Rect(bar.x, bar.y, bar.width * value / target, bar.height), border);
                    GUI.Label(new Rect(bar.xMax + 4f, bar.y - 5f, 50f, 14f), $"{value}/{target}", smallStyle);
                }
            }
        }
        #endregion

        #region----------------( Panning )----------------------------------------------------------------------------//
        private void HandlePanInput(Rect _area)
        {
            var e = Event.current;

            if (e.type == EventType.MouseDown && _area.Contains(e.mousePosition) && (e.button == 0 || e.button == 2))
                dragging = true;
            if (e.type == EventType.MouseUp) dragging = false;

            if (e.type == EventType.MouseDrag && dragging)
            {
                pan += e.delta;
                followProgress = false;
                e.Use();
                Repaint();
            }

            if (e.type == EventType.ScrollWheel && _area.Contains(e.mousePosition))
            {
                if (e.shift) pan.y -= e.delta.y * 18f;
                else pan.x -= (e.delta.y + e.delta.x) * 18f;
                followProgress = false;
                e.Use();
                Repaint();
            }
        }

        private void FollowProgress(Rect _area, BattleSequence _sequence, MapLayout _layout)
        {
            var frontier = int.MaxValue;
            var lastDone = -1;
            foreach (var node in _sequence.Nodes)
            {
                var status = _sequence.StatusOf(node);
                var column = _layout.columns[node];
                if (status == BattleNodeStatus.Available || status == BattleNodeStatus.InProgress) frontier = Mathf.Min(frontier, column);
                if (status == BattleNodeStatus.Complete) lastDone = Mathf.Max(lastDone, column);
            }

            var focus = frontier != int.MaxValue ? frontier : Mathf.Max(lastDone, 0);
            var targetX = -(GutterWidth + 28f + focus * (NodeWidth + GapX)) + _area.width * 0.3f;
            pan.x = Mathf.Lerp(pan.x, Mathf.Min(targetX, 0f), 0.2f);
        }
        #endregion
        #endregion
    }

    [CustomEditor(typeof(BattleScript), true)]
    public class BattleScriptInspector : Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            EditorGUILayout.Space();
            if (GUILayout.Button("Open Sequence Map")) BattleSequenceWindow.Open((BattleScript)target);
        }
    }
