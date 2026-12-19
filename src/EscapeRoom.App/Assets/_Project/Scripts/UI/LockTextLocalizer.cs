using System.Text.RegularExpressions;
using EscapeRoom.App.Bridge;
using EscapeRoom.Core.Enums;

namespace EscapeRoom.App.UI
{
    /// <summary>
    /// Chuyển đổi toàn bộ chuỗi định danh ATM và câu nhắc không dấu từ Core
    /// sang thuật ngữ Khóa an ninh tiếng Việt có dấu nhất quán trên toàn UI/HUD.
    /// </summary>
    public static class LockTextLocalizer
    {
        private static readonly (Regex Pattern, string Replacement)[] Replacements =
        {
            (new Regex(@"\bNhan\s*\[", RegexOptions.IgnoreCase | RegexOptions.Compiled), "Nhấn ["),
            (new Regex(@"\bNhan\s+", RegexOptions.IgnoreCase | RegexOptions.Compiled), "Nhấn "),
            (new Regex(@"\bATM[_\s-]*GREEN\b", RegexOptions.IgnoreCase | RegexOptions.Compiled), "Khóa Xanh lá"),
            (new Regex(@"\bATM[_\s-]*RED\b", RegexOptions.IgnoreCase | RegexOptions.Compiled), "Khóa Đỏ"),
            (new Regex(@"\bATM[_\s-]*PURPLE\b", RegexOptions.IgnoreCase | RegexOptions.Compiled), "Khóa Tím"),
            (new Regex(@"\bATM[_\s-]*YELLOW\b", RegexOptions.IgnoreCase | RegexOptions.Compiled), "Khóa Vàng"),
            (new Regex(@"\bATM[_\s-]*CYAN\b", RegexOptions.IgnoreCase | RegexOptions.Compiled), "Khóa Xanh lam"),
            (new Regex(@"\bm[aá]y\s+ATM\b", RegexOptions.IgnoreCase | RegexOptions.Compiled), "Máy tính khóa"),
            (new Regex(@"\bATM\b", RegexOptions.IgnoreCase | RegexOptions.Compiled), "Khóa an ninh"),
            (new Regex(@"\bda\s+khoa\b", RegexOptions.IgnoreCase | RegexOptions.Compiled), "đã khóa"),
            (new Regex(@"\(\s*Can\s+", RegexOptions.IgnoreCase | RegexOptions.Compiled), "(Cần ")
        };

        /// <summary>
        /// Thay thế mọi mã ATM và câu nhắc không dấu sang tiếng Việt chuẩn.
        /// </summary>
        public static string Localize(string raw)
        {
            if (string.IsNullOrEmpty(raw))
            {
                return string.Empty;
            }

            string result = raw;
            for (int i = 0; i < Replacements.Length; i++)
            {
                result = Replacements[i].Pattern.Replace(result, Replacements[i].Replacement);
            }

            return result;
        }

        /// <summary>
        /// Chuyển màu AtmColor của Core sang tên màu tiếng Việt.
        /// </summary>
        public static string ColorToVietnamese(AtmColor color)
        {
            switch (color)
            {
                case AtmColor.Green:
                    return GameTextCatalog.GetGlobalUi("ColorGreen", "Xanh lá");
                case AtmColor.Red:
                    return GameTextCatalog.GetGlobalUi("ColorRed", "Đỏ");
                case AtmColor.Purple:
                    return GameTextCatalog.GetGlobalUi("ColorPurple", "Tím");
                case AtmColor.Yellow:
                    return GameTextCatalog.GetGlobalUi("ColorYellow", "Vàng");
                case AtmColor.Cyan:
                    return GameTextCatalog.GetGlobalUi("ColorCyan", "Xanh lam");
                default:
                    return color.ToString();
            }
        }

        /// <summary>
        /// Chuyển ShapeType sang mô tả tiếng Việt thân thiện trên HUD.
        /// </summary>
        public static string ShapeToVietnamese(ShapeType shape)
        {
            switch (shape)
            {
                case ShapeType.Cube:
                    return GameTextCatalog.GetGlobalUi("ShapeCube", "Khối Vuông (Cube)");
                case ShapeType.Sphere:
                    return GameTextCatalog.GetGlobalUi("ShapeSphere", "Khối Cầu (Sphere)");
                case ShapeType.Cylinder:
                    return GameTextCatalog.GetGlobalUi("ShapeCylinder", "Khối Trụ (Cylinder)");
                case ShapeType.Capsule:
                    return GameTextCatalog.GetGlobalUi("ShapeCapsule", "Viên Nhộng (Capsule)");
                default:
                    return shape.ToString();
            }
        }
    }
}
