using CoreInspector;
using UnityEngine;

public class Test : MonoBehaviour
{
    private const string Overview = "01 · BoxGroup — Kỹ năng";
    private const string Critical = "02 · FoldoutGroup — Chí mạng";
    private const string RangeBox = "03 · HorizontalGroup — Bố cục ngang";
    private const string RangeRow = RangeBox + "/Range";
    private const string OffsetRow = RangeBox + "/Offset";
    private const string CompareRow = RangeBox + "/Compare";
    private const string Light = CompareRow + "/Đòn nhanh";
    private const string Heavy = CompareRow + "/Đòn mạnh";
    private const string Stats = "04 · VerticalGroup — Hai cột";
    private const string Columns = Stats + "/Columns";
    private const string Attack = Columns + "/Attack";
    private const string Defense = Columns + "/Defense";
    private const string Details = "05 · TabGroup — Chi tiết";
    private const string Tabs = Details + "/Tabs";

    [BoxGroup(Overview)]
    [SerializeField] private string skillName = "Cầu lửa";

    [BoxGroup(Overview), ProgressBar(0, 100, "#308BC9")]
    [SerializeField] private int manaCost = 35;

    [FoldoutGroup(Critical, true)]
    [SerializeField] private bool canCrit = true;

    [FoldoutGroup(Critical), ShowIf(nameof(canCrit))]
    [SerializeField, Range(0, 100)] private int critChance = 25;

    [FoldoutGroup(Critical), ShowIf(nameof(canCrit))]
    [SerializeField] private float multiplier = 1.5f;

    [BoxGroup(RangeBox), HorizontalGroup(RangeRow)]
    [SerializeField] private int min = 80;

    [HorizontalGroup(RangeRow)]
    [SerializeField] private int max = 120;

    [HorizontalGroup(OffsetRow)]
    [SerializeField] private float x = 0f;

    [HorizontalGroup(OffsetRow)]
    [SerializeField] private float y = 1.2f;

    [HorizontalGroup(OffsetRow)]
    [SerializeField] private float z = 2.5f;

    [HorizontalGroup(CompareRow), BoxGroup(Light)]
    [SerializeField] private int hits = 3;

    [BoxGroup(Light)]
    [SerializeField] private float delay = 0.2f;

    [BoxGroup(Light), ProgressBar(0, 100, "#188965")]
    [SerializeField] private int lightDmg = 35;

    [BoxGroup(Heavy)]
    [SerializeField] private int targets = 1;

    [BoxGroup(Heavy)]
    [SerializeField] private float windup = 1.2f;

    [BoxGroup(Heavy), ProgressBar(0, 100, "#C55126")]
    [SerializeField] private int heavyDmg = 90;

    [BoxGroup(Stats), HorizontalGroup(Columns), VerticalGroup(Attack)]
    [Title("Tấn công")]
    [SerializeField] private int power = 40;

    [VerticalGroup(Attack)]
    [SerializeField] private int speed = 15;

    [VerticalGroup(Defense), Title("Phòng thủ")]
    [SerializeField] private int armor = 20;

    [VerticalGroup(Defense)]
    [SerializeField] private int resist = 10;

    [BoxGroup(Details), TabGroup(Tabs, "Thi triển")]
    [SerializeField] private float castTime = 0.4f;

    [TabGroup(Tabs, "Thi triển")]
    [SerializeField] private float cooldown = 3f;

    [TabGroup(Tabs, "Hình ảnh"), PreviewField(64)]
    [SerializeField] private Sprite icon;

    [TabGroup(Tabs, "Hình ảnh")]
    [SerializeField] private Color tint = new Color(1f, 0.45f, 0.1f);

    [TabGroup(Tabs, "Âm thanh")]
    [SerializeField] private AudioClip castSound;

    [TabGroup(Tabs, "Âm thanh")]
    [SerializeField, Range(0f, 1f)] private float volume = 0.8f;

    [Button("In cấu hình ra Console")]
    private void PrintSettings()
    {
        string critical = canCrit ? $"{critChance}% × {multiplier}" : "Tắt";
        Debug.Log(
            $"{skillName} · Mana {manaCost} · Sát thương {min}–{max} · Chí mạng {critical}\n" +
            $"Vị trí xuất chiêu ({x}, {y}, {z})\n" +
            $"Đòn nhanh {hits} lần × {lightDmg} · Cách nhau {delay}s\n" +
            $"Đòn mạnh {heavyDmg} · Mục tiêu {targets} · Lấy đà {windup}s\n" +
            $"Sức mạnh {power} · Tốc độ {speed} · Giáp {armor} · Kháng {resist}\n" +
            $"Thi triển {castTime}s · Hồi chiêu {cooldown}s · Icon {icon} · Màu {tint}\n" +
            $"Âm thanh {castSound} · Âm lượng {volume:P0}", this);
    }

    [Button("Test Button")]
    public void TestButton()
    {
        Debug.Log("Test button clicked!");
    }
}
