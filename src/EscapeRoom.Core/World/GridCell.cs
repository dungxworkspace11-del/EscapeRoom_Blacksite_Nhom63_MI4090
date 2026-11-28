using EscapeRoom.Core.Entities;
using EscapeRoom.Core.Enums;

namespace EscapeRoom.Core.World
{
    /// <summary>
    /// Đại diện 1 ô lưới trên bản đồ phòng (quan hệ Composition với RoomGrid).
    /// </summary>
    public class GridCell
    {
        private readonly GridCoord _coord;
        private GridCellType _cellType;

        public GridCoord Coord => _coord;
        public GridCellType CellType => _cellType;
        public bool IsWalkable => _cellType == GridCellType.Empty;

        public GridCell(GridCoord coord, GridCellType cellType = GridCellType.Empty)
        {
            _coord = coord;
            _cellType = cellType;
        }

        /// <summary>
        /// Cập nhật loại ô lưới (trống, tường hoặc vật cản).
        /// </summary>
        public void SetCellType(GridCellType newType)
        {
            _cellType = newType;
        }
    }
}