//==========================================( Neverway 2027 )=========================================================//
// Author
//  Liz M.
//
// Contributors
//
//
// Description
// 
//====================================================================================================================//

using System;
using System.Collections.Generic;
using UnityEngine;

public class YarnTrail
    {
        public float maxLength;

        private class Segment
        {
            public Transform root;
            public SpriteRenderer sprite;
            public Transform hitbox;
            public Vector3 hitboxScale;
        }

        private readonly List<Vector2> points = new List<Vector2>();
        private readonly List<Segment> segments = new List<Segment>();
        private readonly Func<Transform> spawnSegment;
        private readonly Vector3 baseScale;
        private readonly float spacing;
        private readonly float z;

        public YarnTrail(Func<Transform> _spawnSegment, Vector3 _baseScale, float _spacing, float _maxLength, float _z)
        {
            spawnSegment = _spawnSegment;
            baseScale = _baseScale;
            spacing = _spacing;
            maxLength = _maxLength;
            z = _z;
        }

        public void Update(Vector2 _head, bool _addPoints)
        {
            if (_addPoints && (points.Count == 0 || Vector2.Distance(points[points.Count - 1], _head) >= spacing))
                points.Add(_head);

            Trim(_head);
            Apply(_head);
        }

        public Vector2 PointBehind(Vector2 _head, float _distance)
        {
            var current = _head;
            var remaining = _distance;

            for (var i = points.Count - 1; i >= 0; i--)
            {
                var length = Vector2.Distance(current, points[i]);
                if (length >= remaining) return Vector2.MoveTowards(current, points[i], remaining);
                remaining -= length;
                current = points[i];
            }

            return current;
        }

        private void Trim(Vector2 _head)
        {
            var excess = TotalLength(_head) - maxLength;

            while (excess > 0f && points.Count > 0)
            {
                var next = points.Count > 1 ? points[1] : _head;
                var length = Vector2.Distance(points[0], next);

                if (length <= excess)
                {
                    excess -= length;
                    points.RemoveAt(0);
                }
                else
                {
                    points[0] = Vector2.MoveTowards(points[0], next, excess);
                    excess = 0f;
                }
            }
        }

        private float TotalLength(Vector2 _head)
        {
            var total = 0f;
            for (var i = 0; i < points.Count; i++)
                total += Vector2.Distance(points[i], i + 1 < points.Count ? points[i + 1] : _head);
            return total;
        }

        private void Apply(Vector2 _head)
        {
            for (var i = 0; i < points.Count; i++)
            {
                var a = points[i];
                var b = i + 1 < points.Count ? points[i + 1] : _head;
                var delta = b - a;
                var length = delta.magnitude;

                var segment = GetSegment(i);
                if (length < 0.01f)
                {
                    segment.root.gameObject.SetActive(false);
                    continue;
                }

                segment.root.gameObject.SetActive(true);
                segment.root.position = new Vector3((a.x + b.x) * 0.5f, (a.y + b.y) * 0.5f, z);
                segment.root.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);

                var total = length + 0.02f;
                if (segment.sprite != null && segment.sprite.drawMode != SpriteDrawMode.Simple)
                {
                    segment.sprite.size = new Vector2(total, segment.sprite.size.y);
                    if (segment.hitbox != null)
                        segment.hitbox.localScale = new Vector3(total, segment.hitboxScale.y, segment.hitboxScale.z);
                }
                else
                {
                    segment.root.localScale = new Vector3(total, baseScale.y, baseScale.z);
                }
            }

            for (var i = points.Count; i < segments.Count; i++)
                segments[i].root.gameObject.SetActive(false);
        }

        private Segment GetSegment(int _index)
        {
            while (segments.Count <= _index)
            {
                var root = spawnSegment();
                var segment = new Segment
                {
                    root = root,
                    sprite = root.GetComponent<SpriteRenderer>(),
                    hitbox = root.childCount > 0 ? root.GetChild(0) : null
                };
                if (segment.hitbox != null) segment.hitboxScale = segment.hitbox.localScale;
                segments.Add(segment);
            }
            return segments[_index];
        }
    }