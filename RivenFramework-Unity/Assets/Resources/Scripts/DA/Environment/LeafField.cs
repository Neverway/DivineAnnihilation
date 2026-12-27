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

using System.Collections.Generic;
using UnityEngine;

    [DefaultExecutionOrder(100)]
    public class LeafField : MonoBehaviour
    {
        #region====================================( Variables )======================================================//
        #region----------------( Inspector )--------------------------------------------------------------------------//
        
        [Header("Art")]
        public Sprite[] frames;
        public int restFrame = 0;
        public float animFps = 7f;
        public float leafScale = 1f;
        public Color[] colors =
        {
            new Color(0.85f, 0.42f, 0.12f),
            new Color(0.68f, 0.24f, 0.10f),
            new Color(0.90f, 0.64f, 0.18f),
            new Color(0.50f, 0.27f, 0.12f),
        };
        
        [Header("Opacity")]
        [Range(0f, 1f)] public float fallingOpacity = 1f;
        [Range(0f, 1f)] public float restingOpacity = 1f;
        [Range(0f, 1f)] public float kickedOpacity = 1f;
        public float opacityBlendSpeed = 3f;
 
        [Header("Sorting")]
        public string sortingLayer = "Default";
        public int groundOrder = 1;
        public int airOrder = 100;
 
        [Header("Ground area")]
        public Vector2 areaSize = new Vector2(18f, 5f);
 
        [Header("Amount")]
        public int maxLeaves = 200;
        public int startOnGround = 80;
        public float spawnPerSecond = 3f;
        public Vector2 restSeconds = new Vector2(30f, 60f);
        public float fadeSeconds = 2f;
 
        [Header("Movement")]
        public Vector2 fallHeight = new Vector2(4f, 7f);
        public Vector2 fallSpeed = new Vector2(0.6f, 1.1f);
        public float wind = -0.15f;
        public float swayWidth = 0.3f;
        public float swaySpeed = 2.5f;
        public float gravity = 7f;
        public float airDrag = 1.5f;
 
        [Header("Kicking")]
        public Vector2 kickUp = new Vector2(1.8f, 3.2f);
        public float kickForward = 1f;
        public float kickScatter = 0.8f;
 
        [Header("Look")]
        [Range(0f, 1f)] public float shadowAlpha = 0.25f;
        public bool snapToPixels = true;
        #endregion

        #region----------------( Reference )--------------------------------------------------------------------------//
        #endregion

        #region----------------( External )---------------------------------------------------------------------------//
        #endregion

        #region----------------( Internal )---------------------------------------------------------------------------//
        readonly List<Leaf> active = new List<Leaf>();
        readonly Stack<Leaf> pool = new Stack<Leaf>();
        float spawnTimer;
        #endregion
        #endregion

        #region====================================( Functions )======================================================//
        #region----------------( Inherited )--------------------------------------------------------------------------//
        void Start()
        {
            if (frames == null || frames.Length == 0 || colors.Length == 0)
            {
                Debug.LogError("LeafField needs sprite frames and at least one colour.", this);
                enabled = false;
                return;
            }
     
            for (int i = 0; i < Mathf.Min(startOnGround, maxLeaves); i++)
            {
                Leaf leaf = Spawn(RandomGroundPoint(), 0f);
                Land(leaf);
                leaf.alpha = restingOpacity;
                leaf.restLeft = Random.Range(0f, restSeconds.y);
                Draw(leaf);
            }
        }
 
        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
     
            spawnTimer += dt * spawnPerSecond;
            while (spawnTimer >= 1f)
            {
                spawnTimer -= 1f;
                if (active.Count >= maxLeaves) continue;
     
                float h = Random.Range(fallHeight.x, fallHeight.y);
                Leaf leaf = Spawn(RandomGroundPoint(), h);
                leaf.ground.x -= wind * h / leaf.maxFall;
                Draw(leaf);
            }
     
            foreach (LeafKicker kicker in LeafKicker.All)
                if (kicker.Speed >= kicker.minSpeed)
                    KickAlong(kicker);
     
            for (int i = active.Count - 1; i >= 0; i--)
            {
                Leaf leaf = active[i];
     
                if (leaf.resting)
                {
                    leaf.restLeft -= dt;
                    if (leaf.restLeft <= -fadeSeconds)
                    {
                        leaf.tf.gameObject.SetActive(false);
                        leaf.shadow.gameObject.SetActive(false);
                        pool.Push(leaf);
                        active.RemoveAt(i);
                        continue;
                    }
                    if (leaf.restLeft >= 0f && Mathf.Approximately(leaf.alpha, restingOpacity)) continue;
                }
                else
                {
                    // rises if kicked, then slows to a gentle flutter down
                    leaf.vSpeed = Mathf.Max(leaf.vSpeed - gravity * dt, -leaf.maxFall);
                    leaf.height += leaf.vSpeed * dt;
                    leaf.drift *= Mathf.Exp(-airDrag * dt);
                    leaf.ground += (leaf.drift + Vector2.right * wind) * dt;
                    leaf.ground.y = ClampY(leaf.ground.y);
                    leaf.anim += dt * animFps;
                    leaf.phase += dt * swaySpeed;
     
                    if (leaf.height <= 0f) Land(leaf);
                }
     
                float target = leaf.resting ? restingOpacity : leaf.kicked ? kickedOpacity : fallingOpacity;
                leaf.alpha = Mathf.MoveTowards(leaf.alpha, target, opacityBlendSpeed * dt);
                Draw(leaf);
            }
        }
        #endregion

        #region----------------( External )---------------------------------------------------------------------------//
        #endregion

        #region----------------( Internal )---------------------------------------------------------------------------//
        
        void KickAlong(LeafKicker kicker)
        {
            Vector2 a = Squash(kicker.Previous);
            Vector2 b = Squash(kicker.Current);
            Vector2 ab = b - a;
            Vector2 dir = (kicker.Current - kicker.Previous).normalized;
            float strength = Mathf.Clamp(kicker.Speed / 3f, 0.6f, 1.3f);
     
            foreach (Leaf leaf in active)
            {
                if (!leaf.resting) continue;
     
                Vector2 p = Squash(leaf.ground);
                float t = ab.sqrMagnitude > 0f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude) : 0f;
                if ((p - (a + ab * t)).sqrMagnitude > kicker.radius * kicker.radius) continue;
     
                Kick(leaf, dir * kickForward, strength);
            }
        }
     
        public void Burst(Vector2 worldPosition, float radius, float strength = 1f)
        {
            foreach (Leaf leaf in active)
            {
                Vector2 away = leaf.ground - worldPosition;
                if (leaf.resting && away.magnitude <= radius)
                    Kick(leaf, away.normalized * kickForward * 1.5f, strength);
            }
        }
     
        void Kick(Leaf leaf, Vector2 push, float strength)
        {
            leaf.resting = false;
            leaf.height = 0.01f;
            leaf.kicked = true;
            leaf.vSpeed = Random.Range(kickUp.x, kickUp.y) * strength;
            leaf.drift = push * Random.Range(0.4f, 1.2f) + Random.insideUnitCircle * kickScatter;
            leaf.phase = 0f;
        }
     
        void Land(Leaf leaf)
        {
            leaf.resting = true;
            leaf.height = 0f;
            leaf.kicked = false;
            leaf.drift = Vector2.zero;
            leaf.restLeft = Random.Range(restSeconds.x, restSeconds.y);
        }
     
        Leaf Spawn(Vector2 ground, float height)
        {
            Leaf leaf = pool.Count > 0 ? pool.Pop() : CreateLeaf();
            leaf.tf.gameObject.SetActive(true);
            leaf.ground = ground;
            leaf.height = height;
            leaf.maxFall = Random.Range(fallSpeed.x, fallSpeed.y);
            leaf.vSpeed = -leaf.maxFall;
            leaf.drift = Vector2.zero;
            leaf.phase = Random.Range(0f, Mathf.PI * 2f);
            leaf.anim = Random.Range(0f, frames.Length);
            leaf.color = colors[Random.Range(0, colors.Length)];
            leaf.sr.flipX = Random.value < 0.5f;
            leaf.resting = false;
            leaf.kicked = false;
            leaf.alpha = fallingOpacity;
            active.Add(leaf);
            return leaf;
        }
     
        Leaf CreateLeaf()
        {
            Leaf leaf = new Leaf { sr = CreateRenderer("Leaf"), shadow = CreateRenderer("Leaf Shadow") };
            leaf.tf = leaf.sr.transform;
            leaf.shadow.sortingOrder = groundOrder - 1;
            return leaf;
        }
     
        SpriteRenderer CreateRenderer(string objectName)
        {
            GameObject go = new GameObject(objectName);
            go.transform.SetParent(transform, false);
            go.transform.localScale = Vector3.one * leafScale;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sortingLayerName = sortingLayer;
            return sr;
        }
     
        void Draw(Leaf leaf)
        {
            bool airborne = !leaf.resting;
            int frame = airborne ? (int)leaf.anim % frames.Length
                                 : Mathf.Clamp(restFrame, 0, frames.Length - 1);
     
            float sway = airborne ? Mathf.Sin(leaf.phase) * swayWidth * Mathf.Clamp01(leaf.height) : 0f;
     
            Color c = leaf.color;
            float fade = leaf.resting && leaf.restLeft < 0f ? 1f + leaf.restLeft / fadeSeconds : 1f;
            c.a *= leaf.alpha * fade;
     
            leaf.sr.sprite = frames[frame];
            leaf.sr.color = c;
            leaf.sr.sortingOrder = leaf.height > 0.1f ? airOrder : groundOrder;
            leaf.tf.position = Snap(new Vector3(leaf.ground.x + sway, leaf.ground.y + leaf.height, transform.position.z));
     
            leaf.shadow.gameObject.SetActive(airborne && shadowAlpha > 0f);
            leaf.shadow.sprite = frames[frame];
            leaf.shadow.flipX = leaf.sr.flipX;
            leaf.shadow.color = new Color(0f, 0f, 0f, shadowAlpha * leaf.alpha * fade * Mathf.Clamp01(1f - leaf.height / fallHeight.y));
            leaf.shadow.transform.position = Snap(new Vector3(leaf.ground.x + sway, leaf.ground.y, transform.position.z));
        }
     
        Vector3 Snap(Vector3 p)
        {
            if (!snapToPixels) return p;
            float ppu = frames[0].pixelsPerUnit;
            p.x = Mathf.Round(p.x * ppu) / ppu;
            p.y = Mathf.Round(p.y * ppu) / ppu;
            return p;
        }
     
        static Vector2 Squash(Vector2 v) => new Vector2(v.x, v.y * 2f);
     
        float ClampY(float y) =>
            Mathf.Clamp(y, transform.position.y - areaSize.y / 2f, transform.position.y + areaSize.y / 2f);
     
        Vector2 RandomGroundPoint() =>
            (Vector2)transform.position + new Vector2(
                Random.Range(-0.5f, 0.5f) * areaSize.x,
                Random.Range(-0.5f, 0.5f) * areaSize.y);
     
        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(transform.position, areaSize);
        }
        #endregion
        #endregion
        
        class Leaf
        {
            public Transform tf;
            public SpriteRenderer sr, shadow;
            public Vector2 ground, drift;
            public float height, vSpeed, maxFall, phase, anim, restLeft;
            public bool resting, kicked;
            public float alpha;
            public Color color;
        }
    }
