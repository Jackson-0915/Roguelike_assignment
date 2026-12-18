using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public class UICrosshair : MonoBehaviour
{
    private RectTransform dot;
    private RectTransform canvasRect;
    private Canvas canvas;
    private static UICrosshair activeDot;

    public static Vector2 AimScreenPosition
    {
        get
        {
            Vector2 position = Input.mousePosition;
            Rect bounds = new Rect(0f, 0f, Screen.width, Screen.height);
            Vector2 padding = Vector2.one;
            if (activeDot != null && activeDot.canvas.renderMode == RenderMode.ScreenSpaceOverlay)
            {
                bounds = activeDot.canvas.pixelRect;
                padding = (activeDot.dot.rect.size * 0.5f + Vector2.one * 2f) * activeDot.canvas.scaleFactor;
            }

            return new Vector2(
                Mathf.Clamp(position.x, bounds.xMin + padding.x, bounds.xMax - padding.x),
                Mathf.Clamp(position.y, bounds.yMin + padding.y, bounds.yMax - padding.y));
        }
    }

    void Awake()
    {
        dot = (RectTransform)transform;
        canvasRect = (RectTransform)dot.parent;
        canvas = GetComponentInParent<Canvas>();
        if (canvas != null) CombatFeedback.Create(canvas, dot);

        Image image = GetComponent<Image>();
        image.raycastTarget = false;
        Outline outline = gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(1f, 1f, 1f, 0.8f);
        outline.effectDistance = new Vector2(1.5f, -1.5f);
    }

    void OnEnable()
    {
        if (canvas != null) activeDot = this;
        PositionDot();
    }

    void OnDisable()
    {
        if (activeDot == this) activeDot = null;
    }

    void LateUpdate() => PositionDot();

    void PositionDot()
    {
        if (canvas == null) return;
        Camera uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, AimScreenPosition,
            uiCamera, out Vector2 point))
            return;

        Vector2 halfSize = dot.rect.size * 0.5f + Vector2.one * 2f;
        Rect bounds = canvasRect.rect;
        point.x = Mathf.Clamp(point.x, bounds.xMin + halfSize.x, bounds.xMax - halfSize.x);
        point.y = Mathf.Clamp(point.y, bounds.yMin + halfSize.y, bounds.yMax - halfSize.y);
        dot.localPosition = point;
    }
}
