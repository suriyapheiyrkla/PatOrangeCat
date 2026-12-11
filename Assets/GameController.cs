using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
[RequireComponent(typeof(PlayerState))]
public sealed class GameController : MonoBehaviour
{
    [Header("Battle objects")]
    [SerializeField] private CatOpponent cat;
    [SerializeField] private Image hpFill;
    [SerializeField] private Image relaxFill;
    [SerializeField] private Button patButton;
    [SerializeField] private Button defendButton;

    [Header("Pat settings")]
    [SerializeField, Min(1)] private int relaxationPerPat = 20;

    [Header("Optional - auto finds CatImage under BattleUI")]
    [SerializeField] private Image catImage;

    [Header("Heavy attack warning")]
    [Tooltip("Show this cat while the player decides how to respond to the heavy attack.")]
    [SerializeField] private Sprite hissFace;

    [Header("Cat pictures - optional")]
    [Tooltip("Photo shown when the cat swats back.")]
    [SerializeField] private Sprite attackFace;
    [Tooltip("Photo for a heavy swipe, including a blocked one. Defaults to Attack Face.")]
    [SerializeField] private Sprite heavyAttackFace;
    [Tooltip("Photo shown with MISS. Leave empty to keep the normal cat photo.")]
    [SerializeField] private Sprite dodgeFace;

    [Header("Bottom feedback")]
    [Tooltip("Optional. Assign a separate UI Text (TMP) to position the message yourself.")]
    [SerializeField] private TextMeshProUGUI feedbackText;

    [Header("Popups - optional background art without words")]
    [Tooltip("Turn off to show PAT, MISS and HP changes in the bottom box instead.")]
    [SerializeField] private bool showPopups = true;
    [SerializeField] private bool stackOnCat = true;
    [SerializeField] private Sprite patSticker;
    [SerializeField] private Sprite missSticker;
    [SerializeField] private Sprite damageSticker;
    [SerializeField] private Sprite blockSticker;

    [SerializeField] private BattleAudio sounds = new BattleAudio();
    [SerializeField] private BattleEffects effects = new BattleEffects();

    private Sprite normalFace;
    private CatMove catMove;
    private bool HeavyReady => catMove == CatMove.HeavyAttack;

    private PlayerState player;
    private PlayerAction pat;
    private PlayerAction defend;
    private BattleFeedback feedback;
    private bool busy;
    private bool finished;

    private void Start()
    {
        player = GetComponent<PlayerState>();
        if (!cat || !hpFill || !relaxFill || !patButton || !defendButton)
        {
            Debug.LogError("GameController: check Cat, Hp Fill, Relax Fill, Pat Button and Defend Button.", this);
            return;
        }

        RectTransform battleUI = patButton.transform.parent as RectTransform;
        if (!battleUI)
        {
            Debug.LogError("GameController: place PatButton under BattleUI.", this);
            return;
        }

        if (!catImage)
        {
            Transform found = battleUI.Find("CatImage");
            if (found) catImage = found.GetComponent<Image>();
        }
        if (!catImage)
        {
            Debug.LogError("GameController: drag the CatImage object into the Cat Image field.", this);
            return;
        }

        // อ่านเฉพาะฟอนต์ของปุ่มเดิม ชื่อปุ่ม Pat และ Defend คงเดิมตลอดเกม
        TMP_Text sample = patButton.GetComponentInChildren<TMP_Text>(true);
        TMP_FontAsset font = sample ? sample.font : TMP_Settings.defaultFontAsset;
        RectTransform hpBar = hpFill.rectTransform.parent as RectTransform;
        if (!hpBar || hpBar == battleUI) hpBar = hpFill.rectTransform;

        normalFace = catImage.sprite;
        catImage.preserveAspect = true;
        effects.Setup(battleUI);
        feedback = new BattleFeedback(battleUI, font, hpBar, catImage, patButton, stackOnCat, feedbackText);
        sounds.Setup(gameObject);
        pat = new PatAction(relaxationPerPat);
        defend = new DefendAction();
        patButton.onClick.AddListener(OnPatClicked);
        defendButton.onClick.AddListener(OnDefendClicked);

        RefreshBars();
        OfferTurn();
    }

    // สุ่มก่อนเปิดให้เลือก แล้วใช้ผลนี้ตลอดทั้งเทิร์น
    private void OfferTurn()
    {
        catMove = cat.RandomMove();
        if (HeavyReady) sounds.Warn();
        busy = false;
        catImage.sprite = HeavyReady && hissFace != null ? hissFace : normalFace;
        if (HeavyReady) feedback.Say("HISS! Heavy attack!\nDefend to heal and block.");
        else if (catMove == CatMove.Rest) feedback.Say("Cat resting. Pat or heal!");
        else feedback.Say("Normal attack!\nDefend heals only.");
        SetInput(true);
    }

    private void OnPatClicked()
    {
        if (busy || finished) return;
        StartCoroutine(PlayTurn(pat));
    }

    private void OnDefendClicked()
    {
        if (busy || finished) return;
        StartCoroutine(PlayTurn(defend));
    }

    // ใช้ผลของคำสั่งเดิม เลือกรูปเดียวพร้อมกับป๊อปอัป ไม่สุ่มหลบซ้ำ
    private Sprite GetTurnFace(ActionResult result)
    {
        if (player.IsRelaxed) return normalFace;
        if (result == ActionResult.Dodged)
            return dodgeFace != null ? dodgeFace : normalFace;

        if (catMove == CatMove.Rest) return normalFace;
        if (HeavyReady && heavyAttackFace != null) return heavyAttackFace;
        return attackFace != null ? attackFace : normalFace;
    }

    private IEnumerator PlayTurn(PlayerAction action)
    {
        busy = true;
        SetInput(false);
        int previousRelax = player.CurrentRelaxation;
        int previousHP = player.CurrentHP;

        // PatAction และ DefendAction ใช้ Execute เดียวกัน แต่ให้ผลต่างกัน
        ActionResult result = action.Execute(player, cat);
        catImage.sprite = GetTurnFace(result);
        // แยกเลือดที่ฟื้นจากความเสียหายจริง เช่น 50 → 60 → 45 คือ +10 และ -15
        int hpAfterAction = player.CurrentHP;
        int healed = hpAfterAction - previousHP;
        bool defending = result == ActionResult.Defended;
        bool blocked = defending && HeavyReady;
        bool willAttack = !player.IsRelaxed && catMove != CatMove.Rest;
        if (willAttack && !blocked) cat.AttackPlayer(player, catMove);

        int damage = hpAfterAction - player.CurrentHP;
        int gained = defending ? healed : player.CurrentRelaxation - previousRelax;
        bool showImpact = blocked || damage > 0;
        StartCoroutine(sounds.PlayTurn(result, catMove, damage, player.IsRelaxed, player.IsDead));
        StartCoroutine(effects.PlayTurn(result, showImpact, damage));
        if (showPopups)
        {
            if (result == ActionResult.Patted)
                StartCoroutine(feedback.ShowPat(gained, patSticker));
            else if (result == ActionResult.Dodged)
                StartCoroutine(feedback.ShowMiss(missSticker));
            else if (healed > 0)
                StartCoroutine(feedback.ShowHeal(healed));
        }

        // ให้เห็นหลอดเลือดเพิ่มก่อนลดลงตรงกับจังหวะเสียงตบ
        if (healed > 0 && damage > 0)
        {
            hpFill.fillAmount = (float)hpAfterAction / Mathf.Max(1, player.MaxHP);
            yield return new WaitForSecondsRealtime(BattleAudio.HitDelay);
        }
        RefreshBars();
        if (showPopups && showImpact)
            StartCoroutine(feedback.ShowHit(damage, blocked, blocked ? blockSticker : damageSticker));

        if (player.IsRelaxed || player.IsDead)
        {
            Finish(player.IsRelaxed);
            yield break;
        }

        feedback.ShowTurn(result, catMove, gained, damage, showPopups);

        // รอเฉพาะช่วงแสดงผลหลังเลือก ไม่จับเวลาช่วงรอผู้เล่นกดปุ่ม
        yield return new WaitForSecondsRealtime(BattleFeedback.PopupSeconds + 0.05f);
        OfferTurn();
    }

    private void RefreshBars()
    {
        hpFill.fillAmount = (float)player.CurrentHP / Mathf.Max(1, player.MaxHP);
        relaxFill.fillAmount = (float)player.CurrentRelaxation / Mathf.Max(1, player.MaxRelaxation);
    }

    private void SetInput(bool active)
    {
        patButton.interactable = active;
        defendButton.interactable = active;
    }

    private void Finish(bool won)
    {
        finished = true;
        busy = false;
        SetInput(false);
        feedback.ShowResult(won);
    }

    private void OnDestroy()
    {
        if (patButton) patButton.onClick.RemoveListener(OnPatClicked);
        if (defendButton) defendButton.onClick.RemoveListener(OnDefendClicked);
        if (feedback != null) feedback.Dispose();
    }
}
