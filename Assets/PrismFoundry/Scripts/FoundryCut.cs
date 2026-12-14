using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PrismFoundry
{
    // One overlay draw, including the tunnel, textured polygons and the travelling light.
    public sealed class FoundryCut : Graphic
    {
        private sealed class Shard
        {
            public Vector2[] points;
            public Vector2 pivot, velocity;
            public Vector3 spin;
            public float depth, delay;
        }

        private const float Impact = .285f;
        private const float Duration = .98f;
        private readonly List<Shard> pieces = new List<Shard>(140);
        private readonly System.Random random = new System.Random();
#if !UNITY_LUNA
        private RenderTexture snapshot;
        public override Texture mainTexture => snapshot ? snapshot : Texture2D.whiteTexture;
#endif
        private Material effect;
        private float age;
        private bool glass;
        private static readonly int Age = Shader.PropertyToID("_Age");
        public bool Busy { get; private set; }

        internal static FoundryCut Create(Transform parent)
        {
            var rect = (RectTransform)new GameObject("Glass Cut",typeof(RectTransform)).transform;
            rect.SetParent(parent,false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var cut = rect.gameObject.AddComponent<FoundryCut>();
            var shader = Resources.Load<Shader>("PrismDrift/GlassCut");
#if UNITY_LUNA
            if (shader)
            {
                cut.effect = new Material(shader);
                cut.effect.SetFloat("_LiveGlass",1f);
            }
#else
            if (shader && shader.isSupported) cut.effect = new Material(shader);
#endif
            cut.raycastTarget = true;
            cut.enabled = false;
            return cut;
        }

        internal void Play(bool shatter, Action enter, Action slash, Action burst)
        {
            if (Busy) return;
            Busy = true;
            StartCoroutine(Transition(shatter,enter,slash,burst));
        }

        private IEnumerator Transition(bool shatter, Action enter, Action slash, Action burst)
        {
            try
            {
                glass = shatter && effect != null;
                material = glass ? effect : defaultMaterial;
                bool entered = false;
                if (glass)
                {
                    if (pieces.Count == 0) Partition();
#if !UNITY_LUNA
                    // Capture after Screen Space Overlay has drawn the outgoing buttons and text.
                    yield return new WaitForEndOfFrame();
                    snapshot = RenderTexture.GetTemporary(Screen.width,Screen.height,0,RenderTextureFormat.ARGB32);
                    snapshot.wrapMode = TextureWrapMode.Clamp;
                    snapshot.filterMode = FilterMode.Bilinear;
                    ScreenCapture.CaptureScreenshotIntoRenderTexture(snapshot);
                    enter();
                    entered = true;
#endif
                    slash();
                }
                age = 0;
                bool switched = false;
                enabled = true;
                while (age < (glass ? Duration : .38f))
                {
                    if (!switched && age >= (glass ? Impact : .18f))
                    {
                        switched = true;
                        if (!entered) enter();
                        if (glass) burst();
                    }
                    if (glass) effect.SetFloat(Age,age);
                    // Before impact the cracks animate entirely in the shader.
                    if (!glass || age >= Impact || age == 0f) SetVerticesDirty();
                    yield return null;
                    age += Mathf.Min(.055f,Time.unscaledDeltaTime);
                }
            }
            finally
            {
                enabled = false;
                Busy = false;
                ReleaseFrame();
            }
        }

        private void ReleaseFrame()
        {
#if !UNITY_LUNA
            if (snapshot) RenderTexture.ReleaseTemporary(snapshot);
            snapshot = null;
#endif
        }

        protected override void OnDestroy()
        {
            ReleaseFrame();
            if (effect) Destroy(effect);
            base.OnDestroy();
        }

        private float Range(float low, float high) => Mathf.Lerp(low,high,(float)random.NextDouble());

        // Each spoke ends on the perimeter. Two opposing spokes lie on the slash,
        // and all four corners are explicit, so the unbroken polygons tile the full frame.
        private void Partition()
        {
            var rim = new List<Vector2>();
            Vector2[] anchors = {
                Vector2.zero, Vector2.right, new Vector2(1,.79f), Vector2.one,
                Vector2.up, new Vector2(0,.21f), Vector2.zero
            };
            for (int i = 1; i < anchors.Length; ++i)
            {
#if UNITY_LUNA
                const int density = 3;
#else
                const int density = 6;
#endif
                int steps = Mathf.CeilToInt(Vector2.Distance(anchors[i-1],anchors[i])*density);
                for (int j = 0; j < steps; ++j)
                {
                    float f = j == 0 ? 0 : (j+Range(-.32f,.32f))/steps;
                    rim.Add(Vector2.Lerp(anchors[i-1],anchors[i],f));
                }
            }
            var center = Vector2.one*.5f;
            var rings = new Vector2[5,rim.Count];
            for (int i = 0; i < rim.Count; i++)
            {
                Vector2 ray = rim[i]-center;
                rings[0,i] = center;
                rings[1,i] = center+ray*Range(.065f,.22f);
                rings[2,i] = center+ray*Range(.26f,.48f);
                rings[3,i] = center+ray*Range(.54f,.85f);
                rings[4,i] = rim[i];
            }
            for (int i = 0; i < rim.Count; i++)
            {
                int j = (i+1)%rim.Count;
                Add(center,rings[1,i],rings[1,j]);
                for (int k = 1; k < 4; k++)
                {
                    var a = rings[k,i];
                    var b = rings[k+1,i];
                    var c = rings[k+1,j];
                    var d = rings[k,j];
                    if (Range(0,1) < .44f) { Add(a,b,d); Add(d,b,c); }
                    else Add(a,b,c,d);
                }
            }
        }

        private void Add(params Vector2[] points)
        {
            Vector2 pivot = Vector2.zero;
            foreach (Vector2 p in points) pivot += p;
            pivot /= points.Length;
            Vector2 radial = pivot-Vector2.one*.5f;
            Vector2 tangent = new Vector2(-radial.y, radial.x).normalized;
            pieces.Add(new Shard {
                points = points, pivot = pivot,
                velocity = radial.normalized*Range(.45f,1.02f) + tangent*Range(-.26f,.26f),
                spin = new Vector3(Range(-225,225), Range(-225,225), Range(-95,95)),
                depth = Range(-.42f,.79f), delay = radial.magnitude*.20f+Range(0,.047f)
            });
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect r = rectTransform.rect;
            if (!glass)
            {
                float opacity = Mathf.Clamp01(Mathf.Min(age/.16f,(.38f-age)/.2f));
                FullScreen(mesh,r,0,new Color(.04f,.06f,.16f,opacity));
                return;
            }
            if (age >= Impact && age < .93f) FullScreen(mesh,r,2,Color.white);
            foreach (Shard piece in pieces)
            {
                float t = Mathf.Clamp01((age-Impact-piece.delay)/.54f);
                if (t >= 1) continue;
                float f = t*(.49f+.51f*t);
                Vector2 shift = piece.velocity*f - Vector2.up*(t*t*.23f);
                Vector2 pivot = r.min+Vector2.Scale(piece.pivot+shift,r.size);
                Quaternion turn = Quaternion.Euler(piece.spin*t);
                float foil = Mathf.Abs((turn*Vector3.forward).z);
                var tint = new Color(1,0,1-foil,1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.67f,1,t)));
                int first = mesh.currentVertCount;
                mesh.AddVert(pivot,tint,piece.pivot);
                tint.r = 0;
                int count = piece.points.Length;
                for (int j = 0; j < count; j++)
                {
                    Vector2 uv = piece.points[j];
                    Vector3 offset = turn*(Vector3)Vector2.Scale(uv-piece.pivot,r.size);
                    float perspective = 1f/Mathf.Max(.25f,1-piece.depth*f+offset.z/r.height);
                    mesh.AddVert(pivot+(Vector2)offset*perspective,tint,uv);
                    mesh.AddTriangle(first,first+1+j,first+1+(j+1)%count);
                }
            }
            if (age < .5f) FullScreen(mesh,r,4,Color.white);
        }

        private static void FullScreen(VertexHelper mesh,Rect r,float layer,Color tint)
        {
            int n = mesh.currentVertCount;
            mesh.AddVert(r.min,tint,new Vector2(layer,0));
            mesh.AddVert(new Vector2(r.xMax,r.yMin),tint,new Vector2(layer+1,0));
            mesh.AddVert(r.max,tint,new Vector2(layer+1,1));
            mesh.AddVert(new Vector2(r.xMin,r.yMax),tint,new Vector2(layer,1));
            mesh.AddTriangle(n,n+1,n+2);
            mesh.AddTriangle(n,n+2,n+3);
        }
    }
}
