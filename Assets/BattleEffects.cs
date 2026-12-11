using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// ใช้กับ GameController รุ่นที่มีช่อง Effects ไม่ต้อง Add Component
[System.Serializable]
public sealed class BattleEffects
{
    // ใช้ชื่อตัวแปรเดิมเพื่อรักษารูปที่ลากใส่ Inspector ไว้แล้ว
    [Header("Idle hands in the scene")]
    [SerializeField] private Image leftOrBoth;
    [SerializeField] private Image rightOnly;

    [Header("Pose sprites")]
    [Tooltip("Transparent patting hand. Shown over the cat instead of the idle left hand.")]
    [SerializeField] private Sprite patLeft;
    [Tooltip("One centered picture of both arms. Replaces both idle hands while blocking.")]
    [SerializeField] private Sprite guard;

    [Header("Screen borders")]
    [Tooltip("Full-color overlay when HP is lost. Use a PNG with a transparent center.")]
    [SerializeField] private Sprite redBorder;
    [Tooltip("Full-color overlay for a successful heavy block. Use a PNG with a transparent center.")]
    [SerializeField] private Sprite blueBorder;
    [Tooltip("Optional white border. Tinted automatically if that event has no custom sprite.")]
    [SerializeField] private Sprite whiteBorder;

    [Header("Pat placement")]
    [Tooltip("Point on the visible cat photo. X increases to the right, Y upwards.")]
    [SerializeField] private Vector2 headPoint = new Vector2(.64f, .76f);
    [Tooltip("Contact point on the transparent hand image. Measured from bottom left.")]
    [SerializeField] private Vector2 palmPoint = new Vector2(.62f, .26f);
    [Tooltip("Hand width as a fraction of the cat photo height.")]
    [SerializeField, Range(.25f, 1.2f)] private float handWidth = .57f;
    [SerializeField, Range(.05f, .35f)] private float squash = .18f;
    [SerializeField, Range(.25f, 1f)] private float guardSize = .62f;

    private RectTransform area;
    private Image cat;
    private Sprite idleCat;
    private Image pose;
    private CanvasGroup border;
    private Image borderArt;
    private Image[] strokes;
    private const float HitDelay = .17f; // ตรงกับ BattleAudio
    private const float PatTime = .29f;
    private const float GuardTime = .45f;
    private const float FlashTime = .34f;

    public void Setup(RectTransform battleUI)
    {
        area = battleUI;
        Transform target = area.Find("CatImage");
        if (target) cat = target.GetComponent<Image>();
        if (cat) idleCat = cat.sprite;
        else Debug.LogWarning("BattleEffects: expected CatImage beside PatButton. Check the UI object name.");
        pose = NewImage("HandPose", area);
        pose.enabled = false;
        pose.rectTransform.anchorMin = pose.rectTransform.anchorMax = area.pivot;
        SetupBorder();
    }

    public IEnumerator PlayTurn(ActionResult result, bool willAttack, int damage)
    {
        bool defend = result == ActionResult.Defended;
        bool landed = result == ActionResult.Patted && cat != null && idleCat != null;
        bool red = damage > 0;
        bool blue = defend && willAttack && !red;
        float poseTime = defend ? GuardTime : PatTime;
        float flashStart = red ? HitDelay : 0f;
        float duration = Mathf.Max(poseTime, (red || blue) ? flashStart + FlashTime : 0f);

        // GameController เลือกรูปตอบโต้ไว้แล้ว เก็บไว้ก่อนเพื่อให้มือลูบตรงหัวแมวท่าปกติ
        var photo = cat ? cat.rectTransform : null;
        var reaction = cat ? cat.sprite : null;
        var scale = photo ? photo.localScale : Vector3.one;
        var position = photo ? photo.localPosition : Vector3.zero;
        if (landed) cat.sprite = idleCat;

        bool wasLeft = leftOrBoth && leftOrBoth.enabled;
        bool wasRight = rightOnly && rightOnly.enabled;
        pose.sprite = defend ? guard : patLeft;
        pose.enabled = pose.sprite != null && (defend || cat != null);
        if (pose.enabled)
        {
            if (leftOrBoth) leftOrBoth.enabled = false;
            if (defend && rightOnly) rightOnly.enabled = false;
        }
        if (defend && pose.enabled)
        {
            // รูป Guard ทั้งสองแขนตรงกลางพื้นที่ต่อสู้
            pose.preserveAspect = true;
            pose.rectTransform.pivot = new Vector2(.5f, .5f);
            pose.rectTransform.sizeDelta = area.rect.size * guardSize;
            pose.rectTransform.anchoredPosition = area.rect.center;
        }

        border.alpha = 0f;
        if (red || blue) SelectBorder(red);

        bool restored = false;
        for (float t = 0f; ; t += Time.unscaledDeltaTime)
        {
            if (t < poseTime && !defend && cat)
                DrawPat(t / PatTime, landed, position, scale);

            // คืนค่าครั้งเดียว แม้ชนะหรือแพ้ก่อนถึงเทิร์นถัดไป
            if (!restored && t >= poseTime)
            {
                pose.enabled = false;
                if (leftOrBoth) leftOrBoth.enabled = wasLeft;
                if (defend && rightOnly) rightOnly.enabled = wasRight;
                if (landed && cat)
                {
                    cat.sprite = reaction;
                    photo.localScale = scale;
                    photo.localPosition = position;
                }
                restored = true;
            }
            if (t >= duration) break;
            if ((red || blue) && t >= flashStart)
                border.alpha = .93f * (1f - Mathf.SmoothStep(0f, 1f, (t - flashStart) / FlashTime));
            yield return null;
        }
        border.alpha = 0f;
    }

    private void DrawPat(float phase, bool landed, Vector3 start, Vector3 originalScale)
    {
        var rt = cat.rectTransform;
        // ใช้ขนาดภาพจริงที่วาดใน Image หลัง Preserve Aspect
        Vector2 size = rt.rect.size;
        if (cat.preserveAspect && cat.sprite)
        {
            Vector2 pixels = cat.sprite.rect.size;
            size = pixels * Mathf.Min(size.x / pixels.x, size.y / pixels.y);
        }
        Vector2 bottomLeft = -Vector2.Scale(size, rt.pivot);
        if (landed)
        {
            // ยุบแล้วคลายเพียงรอบเดียว คงขอบล่างของรูปไว้ที่เดิม
            float press = phase < .44f
                ? Mathf.SmoothStep(0f, 1f, (phase - .14f) / .30f)
                : Mathf.SmoothStep(1f, 0f, (phase - .44f) / .42f);
            float amount = squash * press;
            var fixedPoint = new Vector3(bottomLeft.x + size.x * .5f, bottomLeft.y, 0f);
            rt.localScale = Vector3.Scale(originalScale, new Vector3(1f + amount * .32f, 1f - amount, 1f));
            rt.localPosition = start + rt.localRotation * Vector3.Scale(originalScale - rt.localScale, fixedPoint);
        }

        if (!pose.enabled) return;
        Vector2 contact = bottomLeft + Vector2.Scale(size, headPoint);
        Vector2 point = area.InverseTransformPoint(rt.TransformPoint(contact));
        float h = size.y * Mathf.Abs(originalScale.y);
        float width = handWidth * h;
        // ตอน MISS มือจะผ่านไปด้านซ้ายของจุดสัมผัสและไม่บีบรูปแมว
        if (!landed) point.x -= h * .32f;
        float lift = 1f - Mathf.SmoothStep(0f, 1f, phase / .14f)
                          + Mathf.SmoothStep(0f, 1f, (phase - .86f) / .14f);
        point.y += h * .06f * lift;
        pose.preserveAspect = false;
        var hand = pose.rectTransform;
        hand.pivot = palmPoint;
        hand.sizeDelta = new Vector2(width, width * pose.sprite.rect.height / pose.sprite.rect.width);
        hand.anchoredPosition = point;
    }

    private static Image NewImage(string label, Transform parent)
    {
        var obj = new GameObject(label, typeof(RectTransform), typeof(Image));
        obj.layer = parent.gameObject.layer;
        var image = obj.GetComponent<Image>();
        image.raycastTarget = false;
        image.rectTransform.SetParent(parent, false);
        return image;
    }

    private void SetupBorder()
    {
        var obj = new GameObject("BattleBorder", typeof(RectTransform), typeof(CanvasGroup));
        obj.layer = area.gameObject.layer;
        var rect = (RectTransform)obj.transform;
        rect.SetParent(area, false);
        Stretch(rect, 0f, 0f, 1f, 1f);
        border = obj.GetComponent<CanvasGroup>();
        border.blocksRaycasts = false;
        border.interactable = false;
        border.alpha = 0f;

        borderArt = NewImage("BorderArt", rect);
        Stretch(borderArt.rectTransform, 0f, 0f, 1f, 1f);
        borderArt.preserveAspect = false;
        borderArt.enabled = false;

        // เส้นสำรองใช้เมื่อไม่ได้ใส่รูปสำหรับเหตุการณ์นั้น และไม่มี White Border
        strokes = new[] {
            Edge(0f, 0f, 1f, .02f), Edge(0f, .98f, 1f, 1f),
            Edge(0f, .02f, .007f, .98f), Edge(.993f, .02f, 1f, .98f)
        };
    }

    private void SelectBorder(bool tookDamage)
    {
        Sprite custom = tookDamage ? redBorder : blueBorder;
        Color tint = tookDamage ? new Color32(233, 45, 59, 255) : new Color32(40, 169, 255, 255);

        // ใช้สีจริงของรูปที่วาดเอง แต้มสีเฉพาะรูปขาวและเส้นสำรอง
        borderArt.sprite = custom ? custom : whiteBorder;
        borderArt.color = custom ? Color.white : tint;
        bool hasImage = borderArt.sprite != null;
        borderArt.enabled = hasImage;
        foreach (Image stroke in strokes)
        {
            stroke.enabled = !hasImage;
            if (!hasImage) stroke.color = tint;
        }
    }

    private Image Edge(float x0, float y0, float x1, float y1)
    {
        Image edge = NewImage("Edge", border.transform);
        Stretch(edge.rectTransform, x0, y0, x1, y1);
        return edge;
    }

    private static void Stretch(RectTransform rect, float x0, float y0, float x1, float y1)
    {
        rect.anchorMin = new Vector2(x0, y0);
        rect.anchorMax = new Vector2(x1, y1);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }
}
