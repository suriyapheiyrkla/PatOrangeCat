using System.Collections;
using UnityEngine;

// GameController เก็บคลาสนี้ไว้ในช่อง Sounds ของ Inspector
[System.Serializable]
public sealed class BattleAudio
{
    [SerializeField, Range(0f, 1f)] private float volume = 0.8f;
    [Header("Optional clips - leave None to use the included sounds")]
    [SerializeField] private AudioClip pat;
    [SerializeField] private AudioClip miss;
    [SerializeField] private AudioClip hiss;
    [SerializeField] private AudioClip attack;
    [SerializeField] private AudioClip heavyAttack;
    [SerializeField] private AudioClip block;
    [SerializeField] private AudioClip win;
    [SerializeField] private AudioClip lose;

    public const float HitDelay = 0.17f;
    private AudioSource source;

    public void Setup(GameObject owner)
    {
        // แยกเสียงเอฟเฟกต์จากเพลงที่อาจมีอยู่แล้วบน GameManager
        source = owner.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;

        pat = LoadClip(pat, "Pat");
        miss = LoadClip(miss, "Miss");
        hiss = LoadClip(hiss, "Hiss");
        attack = LoadClip(attack, "Attack");
        heavyAttack = LoadClip(heavyAttack, "HeavyAttack");
        block = LoadClip(block, "Block");
        win = LoadClip(win, "Win");
        lose = LoadClip(lose, "Lose");
    }

    private static AudioClip LoadClip(AudioClip custom, string name)
    {
        return custom ? custom : Resources.Load<AudioClip>("PatTheCatSFX/" + name);
    }

    private void Play(AudioClip clip)
    {
        if (source && clip && volume > 0f) source.PlayOneShot(clip, volume);
    }

    public void Warn() => Play(hiss);

    // ใช้ผลเทิร์นจริง การเว้นจังหวะนี้มีผลเฉพาะเสียง
    public IEnumerator PlayTurn(ActionResult result, CatMove move, int damage, bool won, bool lost)
    {
        if (result == ActionResult.Patted) Play(pat);
        else if (result == ActionResult.Dodged) Play(miss);
        else if (result == ActionResult.Defended && move == CatMove.HeavyAttack) Play(block);

        if (damage > 0)
        {
            yield return new WaitForSecondsRealtime(HitDelay);
            Play(move == CatMove.HeavyAttack ? heavyAttack : attack);
        }

        if (won || lost)
        {
            yield return new WaitForSecondsRealtime(0.23f);
            Play(won ? win : lose);
        }
    }
}
