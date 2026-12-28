# CoreInspector — Hướng dẫn sử dụng trong Unity

CoreInspector giúp bạn bố trí Inspector bằng attribute C#, đặt điều kiện hiển thị, tạo nút thao tác và chỉnh sửa dữ liệu lồng nhau. Project `CoreInspector` dùng Unity `6000.3.19f1` và đã tích hợp Odin Serializer.

## Chạy demo có sẵn

1. Trong Unity Hub, thêm thư mục chứa file này bằng **Add project from disk**. Dùng Unity 6000.3.19f1.
2. Mở [CoreInspectorDemo](Assets/Demo/Scenes/CoreInspectorDemo.unity) và chọn **CoreInspector - Layouts**. Thử các nhóm, tab và nút ở Edit Mode.
3. Chọn [SkillLibrary](Assets/Demo/SkillLibrary.asset) để thử bảng, ma trận, kiểu đa hình và Dictionary. Mẫu Quick Start đã có trong Assets/Samples, không cần import lại.
4. Khi dùng trong project khác, chọn **Install package from disk** và trỏ tới [package.json](Packages/com.coreinspector.tools/package.json). Nếu đưa cả project lên Git, thêm `?path=/Packages/com.coreinspector.tools` sau URL kết thúc bằng `.git`.

**Bắt đầu từ đâu?**

| Bạn muốn làm gì? | Cách bắt đầu |
|---|---|
| Thêm nút, thanh giá trị hoặc chia tab | Giữ `MonoBehaviour` hoặc `ScriptableObject`, thêm `using CoreInspector;` và làm theo [ví dụ đầu tiên](#bat-dau). |
| Chọn attribute phù hợp | Xem [bảng tra 21 attribute](#thuoc-tinh). |
| Lưu Dictionary hoặc dữ liệu đa hình | Dùng lớp nền của Odin Serializer theo [ví dụ cấu hình kỹ năng](#du-lieu). |
| Thêm, sửa, xóa hoặc đổi thứ tự phần tử | Xem [thao tác với Dictionary và List](#thao-tac). |
| Field không hiện hoặc dữ liệu không lưu | Xem [cách kiểm tra](#kiem-tra). |

<a id="bat-dau"></a>
## 1. Tạo Inspector đầu tiên

Trong cửa sổ **Project**, tạo file `AttackPreview.cs` trong thư mục script runtime, bên ngoài thư mục `Editor`. Dán đoạn mã sau, đợi Unity biên dịch rồi gắn `AttackPreview` vào một GameObject trống trong scene thử nghiệm.

```csharp
using System.Collections.Generic;
using CoreInspector;
using UnityEngine;

public sealed class AttackPreview : MonoBehaviour
{
    public enum AttackKind { Melee, Ranged }

    [BoxGroup("Đòn đánh"), EnumToggleButtons]
    public AttackKind kind;

    [BoxGroup("Đòn đánh"), ProgressBar(0, 100, "#3284BA")]
    public int damage = 40;

    [FoldoutGroup("Đòn đánh/Chí mạng", true)]
    public bool canCrit = true;

    [FoldoutGroup("Đòn đánh/Chí mạng")]
    [ShowIf("@canCrit && damage > 0")]
    public float critChance = 0.25f;

    [HorizontalGroup("Thông số"), VerticalGroup("Thông số/Trái")]
    public float range = 3f;

    [VerticalGroup("Thông số/Phải")]
    public float cooldown = 1f;

    private static string[] Elements => new[] { "Lửa", "Băng", "Độc" };

    [TabGroup("Chi tiết", "Cấu hình"), ValueDropdown(nameof(Elements))]
    public string element = "Lửa";

    [TabGroup("Chi tiết", "Cấu hình"), InlineEditor]
    public ScriptableObject settings;

    [TabGroup("Chi tiết", "Hình ảnh"), PreviewField(72)]
    public Sprite icon;

    [ListDrawerSettings(NumberOfItemsPerPage = 5)]
    public List<int> hits = new() { 10, 20, 30 };

    [ReadOnly] public int totalDamage;

    [Button("Tính tổng sát thương"), GUIColor(0.5f, 1f, 0.5f)]
    private void CalculateDamage()
    {
        totalDamage = 0;
        foreach (int hit in hits)
            totalDamage += hit;
    }
}
```

Thử ngay trong **Edit Mode**:

1. Bỏ chọn **Can Crit** hoặc kéo **Damage** về 0. Trường **Crit Chance** sẽ ẩn. Bật lại **Can Crit** và tăng **Damage** để hiện trường này.
2. Mở tab **Cấu hình**, chọn nguyên tố. Chuyển sang **Hình ảnh** rồi kéo một Sprite vào **Icon**.
3. Bấm **Tính tổng sát thương**. Với ba giá trị mặc định trong **Hits**, kết quả **Total Damage** là `60`. Nút này chỉ cộng các phần tử của **Hits**.
4. Thêm phần tử thứ sáu vào **Hits** để thử phân trang.

> Nút trong Inspector có thể chạy khi game chưa vào Play Mode. Khi thử `InlineEditor`, hãy dùng bản sao của asset. Thay đổi trong khung này tác động trực tiếp lên asset mà các object khác có thể đang dùng chung.

<a id="thuoc-tinh"></a>
## 2. Bảng tra 21 attribute

### Hiển thị và thao tác

| Cú pháp | Công dụng |
|---|---|
| `[Button("Tính lại")]` | Tạo nút gọi phương thức instance trả về `void`, không có tham số. Khi chọn nhiều object, nút gọi từng object phù hợp. |
| `[ReadOnly]` | Khóa chỉnh sửa trên Inspector. Code vẫn có thể thay đổi giá trị. |
| `[Title("Sát thương")]` | Đặt tiêu đề in đậm phía trên field. |
| `[InfoBox("Đơn vị tính là giây")]` | Thêm hộp thông tin cho người nhập liệu. |
| `[GUIColor(1f, 0.8f, 0.4f)]` | Tô màu field hoặc nút. Có thể truyền thêm kênh alpha. |
| `[Required("Hãy chọn mục tiêu")]` | Báo thiếu chuỗi hoặc tham chiếu. Cảnh báo không chặn lưu. |
| `[ProgressBar(0, 100, "green")]` | Bấm hoặc kéo để chỉnh số. Giá trị tối đa phải lớn hơn tối thiểu. |
| `[EnumToggleButtons]` | Chọn một giá trị enum bằng thanh nút. |

### Điều kiện

| Cú pháp | Khi điều kiện đúng |
|---|---|
| `[ShowIf(nameof(canCrit))]` | Hiện field. |
| `[HideIf("@damage <= 0")]` | Ẩn field. |
| `[EnableIf("@damage >= 10")]` | Cho phép sửa. |
| `[DisableIf(nameof(canCrit))]` | Khóa chỉnh sửa. |

Dùng `nameof` cho một field hoặc property kiểu `bool`. Dùng `@` nếu cần kết hợp nhiều điều kiện. Ví dụ `[ShowIf("@settings != null && settings.name == \"Fire\"")]` kiểm tra tham chiếu trước khi đọc tên.

- Biểu thức đọc dữ liệu từ object gốc trong Inspector. Có thể dùng `this`, truy cập thành viên qua dấu chấm, phép toán số học, so sánh, `&&`, `||`, `!` và `?:`.
- Mỗi biểu thức dài tối đa 512 ký tự. Điều kiện phải trả về `bool`. Dùng một điều kiện cho mỗi field và kết hợp bằng toán tử logic khi cần.
- Chưa hỗ trợ gọi method, gán giá trị, truy cập chỉ số hoặc biến ngữ cảnh như `$value` trong biểu thức. Getter nên tránh thay đổi dữ liệu vì Inspector có thể đọc nhiều lần.
- Khi chọn nhiều object có kết quả điều kiện khác nhau, field hiện ở trạng thái khóa. Thay đổi mới có thể xuất hiện ở lần vẽ Inspector kế tiếp.

### Bố cục

| Cú pháp | Công dụng |
|---|---|
| `[BoxGroup("Combat")]` | Gom các field vào khung. Thêm `ShowLabel = false` để ẩn tên khung. |
| `[FoldoutGroup("Combat/Stats", true)]` | Tạo nhóm con có thể thu gọn. `true` mở sẵn nhóm. |
| `[HorizontalGroup("Row")]` | Xếp các field hoặc nhóm con trên cùng một hàng. |
| `[VerticalGroup("Row/Left")]` | Xếp các field theo chiều dọc trong một cột. |
| `[TabGroup("Details", "Art")]` | Tạo tab `Art` trong cụm `Details`. Dạng `[TabGroup("Art")]` dùng cụm mặc định. |

Đặt cùng đường dẫn để các field vào chung nhóm. Dấu `/` phân cấp cha và con. Khai báo kiểu nhóm cha một lần như ví dụ `Đòn đánh/Chí mạng`. Nếu một đường dẫn có nhiều kiểu nhóm, kiểu được khai báo đầu tiên sẽ được dùng. Bố cục áp dụng cho field cấp gốc của Inspector mặc định do CoreInspector quản lý.

### Chọn giá trị, xem trước và danh sách

| Cú pháp | Công dụng |
|---|---|
| `[ValueDropdown(nameof(Elements))]` | Lấy lựa chọn từ field, property hoặc method không tham số trả về tập giá trị. Kiểu phần tử phải khớp kiểu field. |
| `[PreviewField(72)]` | Xem hình thu nhỏ của asset. Bấm hình để tìm asset trong Project. Chiều cao từ 24 đến 256. |
| `[InlineEditor(Expanded = true)]` | Mở Inspector của object tham chiếu ngay bên dưới field. Chọn một object để sử dụng. |
| `[ListDrawerSettings(NumberOfItemsPerPage = 5)]` | Tùy chỉnh hiển thị, phân trang và quyền chỉnh sửa danh sách. |

`ValueDropdown` cũng nhận biểu thức như `"@Elements"`. Nguồn nên hữu hạn, đọc nhanh và không có tác dụng phụ. Nếu mỗi object có danh sách lựa chọn riêng, hãy chọn từng object để sửa.

<a id="du-lieu"></a>
## 3. Lưu Dictionary và class lồng nhau

Tạo file `SkillBook.cs` bên ngoài thư mục `Editor`. Ví dụ này dùng `SerializedScriptableObject` để lưu cấu hình thành asset. Với component trên GameObject, dùng `SerializedMonoBehaviour`.

```csharp
using System;
using System.Collections.Generic;
using CoreInspector;
using OdinSerializer;
using UnityEngine;

[CreateAssetMenu(menuName = "CoreInspector/Skill Book")]
public sealed class SkillBook : SerializedScriptableObject
{
    [Serializable]
    public sealed class Skill
    {
        public string skillName = "Cầu lửa";
        public int power = 25;

        [ListDrawerSettings(NumberOfItemsPerPage = 4)]
        public List<int> hits = new() { 10, 15 };

        public Dictionary<string, float> costs = new() { ["Mana"] = 5f };
    }

    [OdinSerialize]
    private Dictionary<string, Skill> skills = new()
    {
        ["Fireball"] = new Skill()
    };

    [OdinSerialize]
    private Dictionary<string, List<Skill>> waves = new();
}
```

Trong cửa sổ **Project**, chọn **Create → CoreInspector → Skill Book**. Chọn asset mới để thấy **Skills** và **Waves** trong Inspector. Có thể kéo asset này vào **Settings** của `AttackPreview` để thử sửa ngay trong component.

**Chọn cách lưu dữ liệu**

- Giữ các field Unity đã lưu được ở cơ chế mặc định. Với field private thông thường, dùng `[SerializeField]`.
- Với Dictionary private như ví dụ trên, dùng `[OdinSerialize]` và lớp nền của Odin. Chỉ thêm attribute lên `MonoBehaviour` thông thường sẽ thiếu bước lưu và phục hồi dữ liệu của Odin.
- Khi muốn Odin quản lý riêng một field mà Unity cũng có thể lưu, dùng `[System.NonSerialized, OdinSerialize]`. Sao lưu và kiểm tra dữ liệu trước khi đổi cách lưu field đã tồn tại.

<a id="thao-tac"></a>
## 4. Chỉnh sửa Dictionary và List

### Thực hành với Skill Book

1. Trong **Skills**, bấm **Edit** tại dòng `Fireball`. Mở **Skill**, đổi **Power** thành `40`, rồi mở **Costs** và thêm `Stamina` bằng **+ Add entry**.
2. Mở **Hits**, chọn **+ Add element** và nhập `20`. Kéo tay nắm `≡` lên chỉ số khác trong cùng danh sách hoặc bấm **↑** và **↓**.
3. Bấm **Cancel**, mở lại dòng và kiểm tra **Power** vẫn là `25`. Lặp lại rồi bấm **Save** để áp dụng cả dòng.
4. Trong **Waves**, bấm **+ Add**, nhập key `Wave01`. Nếu giá trị đang là `null`, bấm **Create list**. Bấm **+ Add element**, sau đó **Create Skill** để tạo phần tử và nhập dữ liệu.
5. Bấm **Save** trong Inspector, lưu project rồi mở lại asset để kiểm tra dữ liệu. Thử **Undo** và **Redo** trên asset thử nghiệm.

| Thao tác | Thời điểm thay đổi có hiệu lực |
|---|---|
| **+ Add** hoặc **Edit** trên một dòng Dictionary | Sau khi bấm **Save**. **Cancel** bỏ bản nháp. |
| Nút **−** trên bảng Dictionary ngoài cùng | Xóa ngay. Dùng Undo để khôi phục. |
| Nút **−** trong List hoặc Dictionary con của bản nháp | Áp dụng cùng lần **Save** của dòng ngoài cùng. |
| Sửa List thông thường do Unity quản lý | Theo thao tác Inspector của Unity, không có bước lưu bản nháp riêng. |
| **Set null** | Xóa tham chiếu trong bản nháp. Dùng **Create** để tạo lại nếu kiểu dữ liệu cho phép. |

Dictionary hiển thị 20 dòng mỗi trang. Key trùng hoặc `null` sẽ bị từ chối. Nếu có thông báo dữ liệu đã thay đổi trong lúc sửa, hãy ghi lại giá trị cần giữ, bấm **Cancel** và mở lại dòng.

### Tùy chọn ListDrawerSettings

| Tùy chọn | Mặc định | Ý nghĩa |
|---|---|---|
| `Expanded` | `true` | Mở danh sách khi hiển thị lần đầu. |
| `ShowPaging` | `true` | Chia trang. |
| `NumberOfItemsPerPage` | `10` | Số phần tử mỗi trang, tối thiểu là 1. |
| `ShowItemCount` | `true` | Hiện tổng số phần tử. |
| `DraggableItems` | `true` | Cho phép kéo thả và dùng nút lên/xuống. |
| `HideAddButton` | `false` | Ẩn nút thêm. |
| `HideRemoveButton` | `false` | Ẩn nút xóa. |
| `IsReadOnly` | `false` | Khóa chỉnh sửa danh sách. |

### Phạm vi hỗ trợ

- Key đơn giản gồm `string`, `int`, `long`, `float`, `double`, `bool`, enum, `Color`, `Vector2`, `Vector3`, `Vector2Int`, `Vector3Int` và tham chiếu Unity. Key kiểu class phức tạp chưa có trình sửa riêng.
- Value có thể là class, `List<T>` hoặc `Dictionary<TKey, TValue>` lồng nhau. Dùng **Choose** với interface hoặc lớp trừu tượng có lớp triển khai phù hợp. Để tạo class mới từ Inspector, class cần constructor không tham số.
- Drawer lồng nhau chỉnh các field được serialize, giới hạn độ sâu 12 cấp. Khi nhiều nơi cùng tham chiếu một object, chỉnh nội dung object đó sẽ ảnh hưởng các nơi dùng chung.
- Chọn một object để chỉnh Dictionary, List tùy chỉnh hoặc Inline Editor. Với prefab instance, mở prefab gốc trong Prefab Mode để chỉnh dữ liệu Odin. Thay đổi prefab gốc có thể ảnh hưởng nhiều instance.

<a id="kiem-tra"></a>
## 5. Kiểm tra khi gặp vấn đề

| Hiện tượng | Cách kiểm tra |
|---|---|
| Không thấy nút hoặc nhóm | Kiểm tra `using CoreInspector;`, lỗi trong Console và Custom Editor của kiểu đang chọn. Custom Editor riêng được ưu tiên. |
| Điều kiện báo lỗi | Kiểm tra chính tả, chữ hoa/thường, kiểu trả về và đối tượng `null`. Thử `nameof` với một property `bool` đơn giản. |
| Dropdown trống | Kiểm tra nguồn có phần tử, đúng kiểu và method không cần tham số. |
| Dictionary không hiện | Kiểm tra lớp nền Odin, `[OdinSerialize]` trên field private và chỉ chọn một object. |
| Không sửa được một dòng | Kiểm tra `[ReadOnly]`, `IsReadOnly`, prefab instance hoặc bản nháp khác đang mở. |
| Muốn kiểm tra sau khi sửa thư viện | Mở **Window → General → Test Runner**, chọn **EditMode**, lọc `CoreInspector` và chạy các test đã lọc. |

## Cài đặt CoreInspector 1.0.0

Trong Unity 6.3 LTS chọn **Window → Package Manager → + → Install package from tarball** và chọn `com.coreinspector.tools-1.0.0.tgz`. Hoặc chọn **Install package from disk** với `Packages/com.coreinspector.tools/package.json`. Chỉ chọn một cách. Tránh cài trùng trong project đã chứa CoreInspector hoặc OdinSerializer.

Nếu tự đưa lên Git, đặt nội dung thư mục `Packages/com.coreinspector.tools` ở gốc repo. Chọn **Install package from git URL** và nhập URL clone. Chỉ nối `#v1.0.0` nếu đã tạo tag đó. Với asmdef riêng, tham chiếu `CoreInspector.Runtime`, `OdinSerializer` khi cần và `CoreInspector.Editor` cho mã Editor.

## Bảng, ma trận, đa hình và cửa sổ chỉnh sửa

Trong Package Manager, import **Samples → Quick Start**. Chọn **Assets → Create → CoreInspector → Skill Library**. Mở **Tools → CoreInspector → Asset Browser**, tìm tên asset vừa tạo. Xem mã mẫu ở `Samples~/QuickStart/SkillLibrary.cs`.

- `[TableList(NumberOfItemsPerPage = 5)]` cho list hoặc mảng một chiều do Unity serialize. Mỗi field hiển thị của hàng là một cột. Chỉnh ô, đổi thứ tự, thêm hoặc xóa hàng. Kiểm tra giá trị hàng mới vì Unity có thể sao chép hàng trước. Dùng `IsReadOnly = true` để khóa.
- `[OdinSerialize, TableMatrix]` cho `int[,]`, `bool[,]` hoặc kiểu ô đơn giản trên lớp nền Odin. Chỉ số đầu là hàng. Đổi Rows và Columns để chỉnh kích thước tới 256 mỗi chiều. Thu nhỏ bỏ các ô ngoài vùng mới. Có thể đặt `Resizable = false` hoặc `IsReadOnly = true`.
- `[SerializeReference, Polymorphic]` cho phép chọn lớp triển khai trên field interface hoặc lớp cơ sở. Lớp cần `[Serializable]` và constructor không tham số. Đổi kiểu tạo instance mới. Dùng Undo để khôi phục. Với Odin, dùng `[OdinSerialize, Polymorphic]` và chọn Edit trước khi đổi kiểu và Save.
- Asset Browser duyệt ScriptableObject chính dưới Assets và lọc theo đường dẫn. Thay đổi tác động trực tiếp lên asset. Để làm cửa sổ riêng, kế thừa `CoreMenuEditorWindow` trong thư mục Editor, override `BuildMenu()` rồi gọi `Add("Skills/Fire", asset)` cho từng mục. Đăng ký cửa sổ bằng `[MenuItem]`.

Để chạy test package, cài Unity Test Framework và thêm `"testables": ["com.coreinspector.tools"]` vào manifest project, giữ các mục hiện có. Lọc `CoreInspector` trong Test Runner → EditMode. Kiểm tra riêng trên thiết bị đích khi dùng IL2CPP.

## 6. Mã nguồn và giấy phép

- [Attribute dùng trong script](Packages/com.coreinspector.tools/Runtime/) và [mã Inspector, drawer, test](Packages/com.coreinspector.tools/Editor/).
- [Odin Serializer trong project](Packages/com.coreinspector.tools/OdinSerializer/) được lấy từ [mã nguồn Sirenix](https://github.com/TeamSirenix/odin-serializer/tree/7ee60d869707b009bf68e8206ded5235d2e7bd88) theo [Apache License 2.0](Packages/com.coreinspector.tools/OdinSerializer/LICENSE.txt). Project đã có thư viện này, tránh import thêm bản thứ hai.
- CoreInspector tự triển khai phần giao diện và dùng namespace `CoreInspector`. Các ví dụ dành cho API trong project này. [Tài liệu tiếng Anh](core-inspector.md) được giữ riêng.



