using UnityEngine;
using UnityEngine.UI;

// Reticle that tells by shape as well as colour what a click will do:
// a small dot normally, a full ring around it over something to grab, and four corner arcs over a
// surface the teleport can land on. Built on top of the scene's crosshair image, which it hides.
public class Crosshair : MonoBehaviour
{
    public enum State { Idle, Grab, Teleport }

    const float Ease = 0.08f;

    Image dot, ring, corners;
    Transform holder;
    State state = State.Idle;
    float grab, teleport; // 0..1 blend of each look

    private void Awake()
    {
        var own = GetComponent<Image>();
        if (own != null) own.color = Color.clear;

        // The scene's crosshair object is scaled up (18x) to make its 2 px square visible;
        // undo that so the parts below are drawn at their real pixel size.
        holder = new GameObject("Reticle", typeof(RectTransform)).transform;
        holder.SetParent(transform, false);
        float s = Mathf.Abs(transform.localScale.x) > 0.0001f ? transform.localScale.x : 1f;
        holder.localScale = Vector3.one / s;

        dot = Part("Dot", UiKit.Dot(), 6f);
        ring = Part("Ring", UiKit.Ring(64, 6f, 0), 30f);
        corners = Part("Corners", UiKit.Ring(64, 6f, 4), 34f);
        Apply();
    }

    Image Part(string name, Sprite sprite, float size)
    {
        var img = UiKit.NewImage(holder, name, Color.white, sprite);
        img.rectTransform.anchorMin = img.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        img.rectTransform.sizeDelta = new Vector2(size, size);
        return img;
    }

    public void Set(State s) => state = s;

    private void Update()
    {
        float step = Time.unscaledDeltaTime / Ease;
        grab = Mathf.MoveTowards(grab, state == State.Grab ? 1f : 0f, step);
        teleport = Mathf.MoveTowards(teleport, state == State.Teleport ? 1f : 0f, step);
        Apply();
    }

    void Apply()
    {
        Color idle = new Color(1f, 1f, 1f, 0.75f);
        Color tint = Color.Lerp(Color.Lerp(idle, UiKit.Accent, grab), UiKit.Ready, teleport);
        dot.color = tint;
        ring.color = new Color(UiKit.Accent.r, UiKit.Accent.g, UiKit.Accent.b, 0.9f * grab);
        ring.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.6f, 1f, grab);
        corners.color = new Color(UiKit.Ready.r, UiKit.Ready.g, UiKit.Ready.b, 0.9f * teleport);
        corners.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.4f, 1f, teleport);
    }
}
