using System;
using System.Collections.Generic;
using EscapeRoom.Core.Entities;
using EscapeRoom.Core.Enums;
using EscapeRoom.Core.Interfaces;

namespace EscapeRoom.Core.World
{
    /// <summary>
    /// Bản đồ lưới 2D của phòng (thực thi IRoomGrid để TV1 dùng cho thuật toán A*).
    /// Quan hệ Composition (1..*) với GridCell: tự khởi tạo và quản lý vòng đời mọi ô lưới.
    /// </summary>
    public class RoomGrid : IRoomGrid
    {
        private readonly int _width;
        private readonly int _height;
        private readonly float _cellSize;
        private readonly Vec3 _origin;
        private readonly GridCell[,] _cells;

        public int Width => _width;
        public int Height => _height;
        public float CellSize => _cellSize;
        public Vec3 Origin => _origin;

        public RoomGrid(
            int width,
            int height,
            float cellSize,
            Vec3 origin,
            IEnumerable<GridCoord> blockedCells = null)
        {
            if (width <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(width), "Chiều rộng lưới phải lớn hơn 0.");
            }

            if (height <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(height), "Chiều cao lưới phải lớn hơn 0.");
            }

            if (cellSize <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(cellSize), "Kích thước ô lưới phải lớn hơn 0.");
            }

            _width = width;
            _height = height;
            _cellSize = cellSize;
            _origin = origin;
            _cells = new GridCell[width, height];

            InitializeCells();
            ApplyBlockedCells(blockedCells);
        }

        private void InitializeCells()
        {
            for (int x = 0; x < _width; x++)
            {
                for (int z = 0; z < _height; z++)
                {
                    _cells[x, z] = new GridCell(new GridCoord(x, z), GridCellType.Empty);
                }
            }
        }

        private void ApplyBlockedCells(IEnumerable<GridCoord> blockedCells)
        {
            if (blockedCells == null)
            {
                return;
            }

            foreach (GridCoord coord in blockedCells)
            {
                if (IsInBounds(coord))
                {
                    _cells[coord.X, coord.Z].SetCellType(GridCellType.Obstacle);
                }
            }
        }

        /// <summary>
        /// Kiểm tra tọa độ ô có nằm trong phạm vi hợp lệ của lưới không.
        /// </summary>
        public bool IsInBounds(GridCoord coord)
        {
            return coord.X >= 0 && coord.X < _width
                && coord.Z >= 0 && coord.Z < _height;
        }

        /// <summary>
        /// Kiểm tra ô lưới có thể đi qua được hay không (dùng cho A* Pathfinding).
        /// </summary>
        public bool IsWalkable(GridCoord coord)
        {
            if (!IsInBounds(coord))
            {
                return false;
            }

            return _cells[coord.X, coord.Z].IsWalkable;
        }

        /// <summary>
        /// Lấy loại ô lưới tại tọa độ cho trước (ngoài biên trả về Wall).
        /// </summary>
        public GridCellType GetCellType(GridCoord coord)
        {
            if (!IsInBounds(coord))
            {
                return GridCellType.Wall;
            }

            return _cells[coord.X, coord.Z].CellType;
        }

        /// <summary>
        /// Đổi tọa độ thế giới 3D sang chỉ số ô lưới (X, Z).
        /// </summary>
        public GridCoord WorldToGrid(Vec3 worldPosition)
        {
            int x = (int)Math.Floor((worldPosition.X - _origin.X) / _cellSize);
            int z = (int)Math.Floor((worldPosition.Z - _origin.Z) / _cellSize);
            return new GridCoord(x, z);
        }

        /// <summary>
        /// Đổi chỉ số ô lưới (X, Z) sang tọa độ tâm ô trong không gian 3D.
        /// </summary>
        public Vec3 GridToWorld(GridCoord coord)
        {
            float worldX = _origin.X + (coord.X + 0.5f) * _cellSize;
            float worldZ = _origin.Z + (coord.Z + 0.5f) * _cellSize;
            return new Vec3(worldX, _origin.Y, worldZ);
        }

        /// <summary>
        /// Cập nhật loại của một ô trong biên lưới.
        /// </summary>
        public void SetCellType(GridCoord coord, GridCellType cellType)
        {
            if (!IsInBounds(coord))
            {
                throw new ArgumentOutOfRangeException(nameof(coord), "Tọa độ ô nằm ngoài phạm vi lưới.");
            }

            _cells[coord.X, coord.Z].SetCellType(cellType);
        }
    }
}