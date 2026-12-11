using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// คลาสนี้รับผิดชอบเฉพาะ UI ใช้ซ้ำทั้งเกมโดยไม่ต้องสร้างป๊อปอัปใหม่ทุกเทิร์น
internal sealed class BattleFeedback
{
    public const float PopupSeconds = 1f;
    private readonly bool stackOnCat;
    private readonly RectTransform layer;
    private readonly RectTransform hpBar;
    private readonly Image portrait;
    private readonly RectTransform patRect;
    private readonly TMP_FontAsset font;
    private readonly TextMeshProUGUI message;
    private readonly Sticker patPopup;
    private readonly Sticker hpPopup;

    public BattleFeedback(RectTransform ui, TMP_FontAsset font, RectTransform hpBar,
                          Image portrait, Button patButton, bool stackOnCat, TextMeshProUGUI feedbackText)
    {
        this.stackOnCat = stackOnCat;
        this.font = font;
        this.hpBar = hpBar;
        this.portrait = portrait;
        patRect = (RectTransform)patButton.transform;

        layer = Box("BattleFeedback", ui);
        // เว้นขอบกรอบวาดมือไว้ทั้งสี่ด้าน ถ้าลาก TMP มาเอง ให้ใช้ตำแหน่งจาก Scene
        message = feedbackText ? feedbackText : Label("TurnMessage", layer, 38f);
        if (!feedbackText)
            Fit(message.rectTransform, 0.345f, 0.015f, 0.64f, 0.125f);
        message.color = Color.black;
        message.enableVertexGradient = false;
        message.alignment = TextAlignmentOptions.Center;
        message.textWrappingMode = TextWrappingModes.Normal;
        message.enableAutoSizing = true;
        message.fontSizeMin = 8f;
        message.fontSizeMax = 38f;
        message.raycastTarget = false;

        patPopup = Popup("PatPopup");
        hpPopup = Popup("HpPopup");
    }

    public void Say(string line) => message.text = line;

    public void ShowTurn(ActionResult result, CatMove move, int gain, int damage, bool showPopups)
    {
        if (result == ActionResult.Defended)
        {
            string heal = gain > 0 ? "+" + gain + " HP" : "No HP gained";
            if (move == CatMove.HeavyAttack) Say(heal + "  |  BLOCKED!");
            else if (move == CatMove.NormalAttack) Say(heal + "  |  -" + damage + " HP");
            else Say(heal + "  |  Cat resting");
            return;
        }

        bool missed = result == ActionResult.Dodged;
        if (!showPopups)
        {
            string pat = missed ? "MISS" : "PAT +" + gain;
            string hit = move == CatMove.Rest ? "No attack" : "-" + damage + " HP";
            Say(pat + "   /   " + hit);
        }
        else if (move == CatMove.Rest) Say("The cat skips its attack.");
        else if (move == CatMove.HeavyAttack) Say("A heavy hit!");
        else if (missed) Say("The cat dodges and swats!");
        else Say("The cat swats back!");
    }

    public void ShowResult(bool won)
    {
        message.fontStyle = FontStyles.Bold;
        message.color = Color.black;
        Say(won ? "YOU WIN!" : "GAME OVER");
    }

    // ภาพเป็นชั้นพื้นหลัง ส่วนตัวอักษรและตัวเลขจริงอยู่ชั้นบนเสมอ
    private sealed class Sticker
    {
        public RectTransform rect;
        public CanvasGroup group;
        public Image face;
        public TextMeshProUGUI label;
    }

    public IEnumerator ShowPat(int gain, Sprite art) =>
        FloatText(patPopup, "PAT +" + gain, new Color32(12, 119, 68, 255), art, true);

    // Pat กับ Defend ใช้ป๊อปอัปช่องเดียวกันได้ เพราะเลือกได้อย่างเดียวในหนึ่งเทิร์น
    public IEnumerator ShowHeal(int amount) =>
        FloatText(patPopup, "+" + amount + " HP", new Color32(15, 133, 75, 255), null, true);

    public IEnumerator ShowMiss(Sprite art) =>
        FloatText(patPopup, "MISS", new Color32(178, 77, 9, 255), art, true);

    public IEnumerator ShowHit(int damage, bool defended, Sprite art)
    {
        if (damage > 0)
            return FloatText(hpPopup, "-" + damage + " HP", new Color32(194, 33, 55, 255), art, false);

        return FloatText(hpPopup, defended ? "BLOCKED" : "0 HP",
                         new Color32(32, 86, 174, 255), art, false);
    }

    private IEnumerator FloatText(Sticker popup, string text, Color color, Sprite art, bool upper)
    {
        popup.label.text = text;
        popup.face.sprite = art;
        popup.face.preserveAspect = art != null;
        popup.face.color = art ? Color.white : color;
        if (art)
            Fit(popup.label.rectTransform, 0.16f, 0.245f, 0.84f, 0.77f);
        else
            Fit(popup.label.rectTransform, 0.06f, 0.06f, 0.94f, 0.94f);
        popup.group.alpha = 1f;
        popup.rect.gameObject.SetActive(true);
        float elapsed = 0f;
        while (elapsed < PopupSeconds)
        {
            float t = elapsed / PopupSeconds;
            Place(popup.rect, upper, 1f - (1f - t) * (1f - t));
            popup.group.alpha = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.62f, 1f, t));
            yield return null;
            elapsed += Time.unscaledDeltaTime;
        }
        popup.rect.gameObject.SetActive(false);
    }

    private void Place(RectTransform popup, bool upper, float rise)
    {
        float unit = Mathf.Min(layer.rect.width / 1920f, layer.rect.height / 1080f);
        float width = 288f * unit;
        float height = 90f * unit;
        float gap = 18f * unit;
        bool nearCat = upper || stackOnCat;
        RectTransform target = nearCat ? portrait.rectTransform : hpBar;
        Rect bounds = target.rect;
        if (nearCat && portrait.preserveAspect && portrait.sprite && portrait.sprite.rect.height > 0f)
        {
            float aspect = portrait.sprite.rect.width / portrait.sprite.rect.height;
            float shown = Mathf.Min(bounds.width, bounds.height * aspect);
            bounds.x += (bounds.width - shown) * target.pivot.x;
            bounds.width = shown;
        }

        Vector2 right = LocalPoint(target, bounds.xMax, bounds.center.y);
        Vector2 left = LocalPoint(target, bounds.xMin, bounds.center.y);
        // แตะขอบรูปเล็กน้อย แต่เว้นช่องไฟระหว่างตัวอักษรและระวังไม่ให้บังปุ่ม
        float offset = nearCat && stackOnCat ? -0.18f * width : gap;
        float x = right.x + offset;
        float limit = layer.rect.xMax - gap;
        if (nearCat)
        {
            float buttonEdge = LocalPoint(patRect, patRect.rect.xMin, 0f).x;
            if (buttonEdge > right.x) limit = Mathf.Min(limit, buttonEdge - gap);
        }
        if (x + width > limit && left.x - offset - width >= layer.rect.xMin + gap)
            x = left.x - offset - width;

        x = Mathf.Clamp(x, layer.rect.xMin + gap, layer.rect.xMax - width - gap);
        float y = right.y + (nearCat ? 68f : 48f) * unit * rise;
        float halfStack = stackOnCat ? 56f * unit : 0f;
        float pad = 0.5f * height + halfStack;
        y = Mathf.Clamp(y, layer.rect.yMin + 0.115f * layer.rect.height + pad, layer.rect.yMax - pad);
        y += upper ? halfStack : -halfStack;
        popup.sizeDelta = new Vector2(width, height);
        popup.anchoredPosition = new Vector2(x, y);
    }

    private Vector2 LocalPoint(RectTransform source, float x, float y)
    {
        return layer.InverseTransformPoint(source.TransformPoint(new Vector3(x, y, 0f)));
    }

    private Sticker Popup(string name)
    {
        var p = new Sticker();
        p.rect = Box(name, layer);
        p.rect.anchorMin = p.rect.anchorMax = new Vector2(0.5f, 0.5f);
        p.rect.pivot = new Vector2(0f, 0.5f);
        p.group = p.rect.gameObject.AddComponent<CanvasGroup>();
        p.group.interactable = false;
        p.group.blocksRaycasts = false;
        p.face = p.rect.gameObject.AddComponent<Image>();
        p.face.raycastTarget = false;
        p.label = Label("Value", p.rect, 50f);
        Fit(p.label.rectTransform, 0.06f, 0.06f, 0.94f, 0.94f);
        p.label.color = Color.white;
        p.label.fontStyle = FontStyles.Bold;
        p.rect.gameObject.SetActive(false);
        return p;
    }

    private TextMeshProUGUI Label(string name, RectTransform parent, float maxSize)
    {
        RectTransform rect = Box(name, parent);
        TextMeshProUGUI tmp = rect.gameObject.AddComponent<TextMeshProUGUI>();
        if (font) tmp.font = font;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.enableAutoSizing = true;
        tmp.fontSizeMin = 8f;
        tmp.fontSizeMax = maxSize;
        tmp.fontSize = maxSize;
        return tmp;
    }

    private static RectTransform Box(string name, RectTransform parent,
        float x1 = 0f, float y1 = 0f, float x2 = 1f, float y2 = 1f)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.layer = parent.gameObject.layer;
        RectTransform rect = (RectTransform)obj.transform;
        rect.SetParent(parent, false);
        Fit(rect, x1, y1, x2, y2);
        return rect;
    }

    private static void Fit(RectTransform rect, float x1, float y1, float x2, float y2)
    {
        rect.anchorMin = new Vector2(x1, y1);
        rect.anchorMax = new Vector2(x2, y2);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    public void Dispose()
    {
        if (layer) Object.Destroy(layer.gameObject);
    }
}
