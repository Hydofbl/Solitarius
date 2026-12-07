using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

// One title-screen entry. Mouse hover selects it, so mouse and keyboard share a single highlight:
// the text brightens and steps a little to the right.
public class TitleMenuItem : MonoBehaviour, IPointerEnterHandler, ISelectHandler, IDeselectHandler
{
    RectTransform text;
    TextMeshProUGUI label;
    float target, current;

    public void Init(RectTransform text, TextMeshProUGUI label)
    {
        this.text = text;
        this.label = label;
        Apply();
    }

    public void OnPointerEnter(PointerEventData e)
    {
        if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject != gameObject)
            EventSystem.current.SetSelectedGameObject(gameObject);
    }

    // The first selection when the menu opens stays silent.
    public static float SoundAfter;

    public void OnSelect(BaseEventData e)
    {
        target = 1f;
        if (Time.unscaledTime >= SoundAfter) Sfx.UI("sfx_ui_hover", 0.6f);
    }

    public void OnDeselect(BaseEventData e) => target = 0f;

    private void OnDisable()
    {
        target = current = 0f;
        Apply();
    }

    private void Update()
    {
        if (Mathf.Approximately(current, target)) return;
        current = Mathf.MoveTowards(current, target, Time.unscaledDeltaTime / 0.12f);
        Apply();
    }

    void Apply()
    {
        float e = current * current * (3f - 2f * current);
        text.offsetMin = new Vector2(Mathf.Lerp(0f, 10f, e), 0f);
        text.offsetMax = new Vector2(Mathf.Lerp(0f, 10f, e), 0f);
        label.color = new Color(1f, 1f, 1f, Mathf.Lerp(0.6f, 1f, e));
    }
}
