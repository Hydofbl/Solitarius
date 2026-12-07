using UnityEngine;

public static class MaterialUtil
{
    // Gives the renderers under root their own copy of a shared material, so
    // per-object state (a glow turning on) does not leak to every object that
    // uses the same asset, and Play mode never writes into the .mat file.
    public static Material Instance(Component root, Material shared)
    {
        if (shared == null) return null;

        Material copy = null;
        foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
        {
            Material[] mats = r.sharedMaterials;
            bool hit = false;
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] != shared) continue;
                if (copy == null) copy = new Material(shared);
                mats[i] = copy;
                hit = true;
            }
            if (hit) r.sharedMaterials = mats;
        }
        return copy != null ? copy : shared;
    }
}
