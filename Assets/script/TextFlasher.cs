using UnityEngine;
using TMPro; // 記得要引用 TextMeshPro

public class TextFlasher : MonoBehaviour
{
    [Header("閃爍設定")]
    public float flashSpeed = 3f; // 閃爍速度，數字越大越快
    [Range(0f, 1f)] public float minAlpha = 0.2f; // 最暗時的透明度 (0=全透明, 1=不透明)
    [Range(0f, 1f)] public float maxAlpha = 1f;   // 最亮時的透明度

    private TextMeshProUGUI textComponent;
    private Color originalColor;

    void Awake() // 使用 Awake 確保在一開始就抓到組件
    {
        // 抓取自己身上的文字組件
        textComponent = GetComponent<TextMeshProUGUI>();
        if (textComponent != null)
        {
            originalColor = textComponent.color; // 記住原本的金色/黃色
        }
    }

    void OnEnable()
    {
        // 每次物件被啟動顯示時，重置顏色
        if (textComponent != null)
        {
            textComponent.color = originalColor;
        }
    }

    void Update()
    {
        if (textComponent == null) return;

        // ★ 關鍵點：
        // 因為 Game Over 時我們把 Time.timeScale 設為 0 了 (遊戲暫停)，
        // 如果用 Time.time，閃爍就會停住。
        // 所以必須用 Time.unscaledTime (不受暫停影響的時間)。

        // 利用 PingPong 產生一個在 minAlpha 和 maxAlpha 之間來回的數值
        float alpha = Mathf.PingPong(Time.unscaledTime * flashSpeed, maxAlpha - minAlpha) + minAlpha;

        // 設定新的顏色 (只改變 Alpha 透明度)
        Color newColor = textComponent.color;
        newColor.a = alpha;
        textComponent.color = newColor;
    }
}