using UnityEngine;
using UnityEngine.Rendering;

namespace PrismFoundry
{
    // The two renderers retain the outgoing pair while the queue advances.
    // Coated rotates the sealed triangular prisms around their baked centroids.
    internal sealed class FoundryFracture
    {
        private static readonly int BurstId = Shader.PropertyToID("_Burst");
        private readonly MeshFilter filter;
        private readonly MeshRenderer renderer;
        private readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        private Vector4 flight;
        private float duration;

        public FoundryFracture(Transform parent, string name, Material material)
        {
            var fragment = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            fragment.transform.SetParent(parent, false);
            filter = fragment.GetComponent<MeshFilter>();
            renderer = fragment.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.enabled = false;
        }

        public void Release(MeshFilter source, MeshRenderer surface, int mode, float force, float seconds, float gain)
        {
            filter.sharedMesh = source.sharedMesh;
            filter.transform.localPosition = source.transform.localPosition;
            filter.transform.localRotation = source.transform.localRotation;
            filter.transform.localScale = source.transform.localScale;
            surface.GetPropertyBlock(block);
            renderer.enabled = true;
            duration = Mathf.Max(.1f,seconds);
            flight = new Vector4(.001f, force, mode, gain);
            Tick(0f);
        }

        public void Clear() => renderer.enabled = false;

        public void Tick(float dt)
        {
            if (!renderer.enabled) return;
            flight.x += dt / duration;
            if (flight.x >= .87f)
            {
                Clear();
                return;
            }
            block.SetVector(BurstId,flight);
            renderer.SetPropertyBlock(block);
        }
    }
}
