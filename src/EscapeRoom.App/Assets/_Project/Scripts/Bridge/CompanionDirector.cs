using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using EscapeRoom.App.UI;
using EscapeRoom.Core.DTOs;
using EscapeRoom.Core.Entities;
using EscapeRoom.Core.Enums;
using EscapeRoom.Core.Interfaces;
using EscapeRoom.Core.Rules;
using EscapeRoom.Core.World;
using UnityEngine;

namespace EscapeRoom.App.Bridge
{
    /// <summary>
    /// Bộ não trợ lý toàn năng K.A.I (tầng App, không chạm Core):
    /// - Tính cách hóm hỉnh, hơi châm biếm kiểu GLaDOS / Wheatley nhưng tận tâm dẫn đường.
    /// - Đảm nhận 100% thông báo gameplay (thay thế hoàn toàn Toast), tự nhắc đáp án khi đứng gần khóa
    ///   sau khi đã đọc máy trạm [E], và trả về ID mục tiêu để bắn Ping 3D khi bấm [H].
    /// </summary>
    public sealed class CompanionDirector
    {
        private const string CompanionSpeaker = "K.A.I // TRỢ LÝ GIẢI MÃ";
        private const string StaticSpeaker = "TÍN HIỆU XA // BỘ ĐÀM RÈ";

        private static readonly string[] MatchPraiseLines =
        {
            "Ồ, ra gì phết đấy! Ngàm {0} vào chốt rồi — còn {1} ngàm nữa thôi, đừng chủ quan nhé.",
            "Nghe tiếng chốt cạch chưa? Khóa {0} chuẩn đét rồi — giữ nguyên đừng bấm nữa, còn {1} ngàm.",
            "Tuyệt vời, một khóa nữa khớp xanh ({0})! Chỉ còn {1} ngàm nữa là thoát."
        };

        private readonly RadioCommsView _chatView;
        private readonly HashSet<string> _announcedFlags = new HashSet<string>();
        private readonly Dictionary<string, float> _lastAtmHintTimes = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);

        private string _currentLevelId = string.Empty;
        private float _sectorElapsed;
        private float _lastChatTime = -99f;
        private int _matchPraiseCursor;
        private int _lockInteractCount;
        private int _unmatchedTurnsSinceMatch;
        private bool _wasLaserDeathBeforeRetry;
        private bool _hasReadCurrentTerminal;

        public bool HasReadCurrentTerminal => _hasReadCurrentTerminal;

        public CompanionDirector(RadioCommsView chatView)
        {
            _chatView = chatView;
        }

        public void OnSectorEntered(LevelDataDto dto, LevelLoreEntry lore, bool hasRadio)
        {
            if (_chatView == null || dto == null)
            {
                return;
            }

            _currentLevelId = dto.LevelId ?? string.Empty;
            _sectorElapsed = 0f;
            _lockInteractCount = 0;
            _unmatchedTurnsSinceMatch = 0;
            _hasReadCurrentTerminal = false;
            _lastAtmHintTimes.Clear();

            if (!hasRadio)
            {
                return;
            }

            if (_wasLaserDeathBeforeRetry)
            {
                _wasLaserDeathBeforeRetry = false;
                Say(
                    "Chà, vừa bị nướng chín một lần rồi rút kinh nghiệm chưa? Nhịp laser ở đây chớp tắt rất đều — đứng sát vạch an toàn, đợi tia tắt hẳn rồi hãy bước qua.",
                    CompanionMood.Hint,
                    urgent: true);
                return;
            }

            string intro = lore != null && !string.IsNullOrWhiteSpace(lore.RadioIntro)
                ? lore.RadioIntro
                : $"Kênh liên lạc ổn định tại {dto.LevelId}. Cứ bình tĩnh quan sát, bí quá thì bấm [H] tôi đánh dấu đường cho.";

            Say(intro, CompanionMood.Calm, urgent: true);
        }

        public void OnNeedRadioFirst()
        {
            if (_announcedFlags.Add("LV01_STATIC_CALL"))
            {
                SayStatic(
                    "Rè... Alo? Đối tượng vừa tỉnh dậy kia — đừng đứng ngắm tường nữa, lại chiếc bàn dưới đèn vàng bên trái bấm [E] nhặt bộ đàm lên giùm tôi cái!",
                    urgent: true);
            }
        }

        public void OnHintPressedWithoutRadio()
        {
            SayStatic(
                "Rè... Cậu đang nói chuyện với không khí đấy à? Ra bàn bên trái nhặt bộ đàm [E] trước rồi mới bấm [H] gọi tôi được chứ!",
                urgent: true);
        }

        public void OnWalkieTalkiePickedUp(LevelDataDto dto, LevelLoreEntry lore)
        {
            _announcedFlags.Add("LV01_RADIO_ONLINE");
            Say(
                "A, tín hiệu nét căng rồi! Tôi là K.A.I — bộ não duy nhất còn lành lặn trong cái ổ chuột này. Đi bằng WASD, nhấn [F] bật đèn pin hoặc [V] đổi góc nhìn nhé.",
                CompanionMood.Solved,
                urgent: true);

            Say(
                "Muốn mở cửa thoát hiểm thì nhìn màn hình máy trạm ngay phía trên bàn, bấm [E] đọc mã cửa trước đi — tôi đứng đây chấm điểm IQ của cậu.",
                CompanionMood.Hint,
                urgent: false);
        }

        public void OnTerminalRead()
        {
            if (!_hasReadCurrentTerminal)
            {
                _hasReadCurrentTerminal = true;
                if (_announcedFlags.Add($"TERM_READ_{_currentLevelId}"))
                {
                    Say(
                        "Tốt, dữ liệu mã khóa đã chép thẳng vào Sổ tay [J] rồi đấy. Lại gần từng trạm khóa bên dưới, tôi sẽ nhắc phụ cậu xem cần xoay hình nào!",
                        CompanionMood.Hint);
                }
            }
        }

        public void OnClueBoardEntered()
        {
            if (!_hasReadCurrentTerminal && _announcedFlags.Add($"CLUE_{_currentLevelId}"))
            {
                Say(
                    "Đó là máy trạm dữ liệu phân khu. Bấm [E] kiểm tra màn hình xem K để lại mật mã mở cổng gì nào.",
                    CompanionMood.Hint);
            }
        }

        public void OnAtmProximity(GameSession session, string atmId, bool isInRange, bool isLocked, string requiredKeycardId)
        {
            if (!isInRange || string.IsNullOrEmpty(atmId))
            {
                return;
            }

            if (isLocked)
            {
                if (_announcedFlags.Add($"LOCKED_{_currentLevelId}_{atmId}"))
                {
                    Say(
                        $"Ê khoan, trạm này khóa cứng bằng giao thức an ninh rồi — nó đòi thẻ từ {requiredKeycardId}. Đi loanh quanh nhặt thẻ phát sáng vàng trước đi.",
                        CompanionMood.Alert,
                        urgent: true);
                }
                return;
            }

            float now = Time.unscaledTime;
            if (_lastAtmHintTimes.TryGetValue(atmId, out float lastTime) && now - lastTime < 9f)
            {
                return;
            }

            RoomLevel room = session?.CurrentLevel;
            IAtmDevice atm = room != null ? room.GetAtmById(atmId) : null;
            if (room == null || atm == null)
            {
                return;
            }

            if (!_hasReadCurrentTerminal)
            {
                if (_announcedFlags.Add($"UNREAD_AT_LOCK_{_currentLevelId}"))
                {
                    Say(
                        "Cậu định bấm bừa cầu may à? Quay lại màn hình máy trạm trên tường bấm [E] đọc mã khóa trước đi cho đỡ tốn công!",
                        CompanionMood.Calm);
                    _lastAtmHintTimes[atmId] = now;
                }
                return;
            }

            int slotIdx = atm.PrimarySlotIndex;
            if (slotIdx >= 0 && slotIdx < room.ShapeSlots.Count)
            {
                var slot = room.ShapeSlots[slotIdx];
                string colorVn = LockTextLocalizer.ColorToVietnamese(atm.Color);
                string curShapeVn = ShapeToVietnamese(slot.CurrentShape);
                string targetShapeVn = ShapeToVietnamese(slot.TargetShape);

                if (slot.IsMatched)
                {
                    Say(
                        $"Khoan tay! Ngàm {colorVn} đã khớp chuẩn {targetShapeVn} rồi — cậu mà bấm [E] thêm phát nữa là tự phá công sức của mình đấy.",
                        CompanionMood.Solved);
                }
                else
                {
                    Say(
                        $"Trạm {colorVn} đang là {curShapeVn}, nhưng máy trạm ghi cổng cần {targetShapeVn}. Bấm [E] xoay tiếp đi nào, dễ ợt mà!",
                        CompanionMood.Hint);
                }
                _lastAtmHintTimes[atmId] = now;
            }
        }

        public void OnShapeChanged(int slotIndex)
        {
            _lockInteractCount++;
            _unmatchedTurnsSinceMatch++;

            if (_unmatchedTurnsSinceMatch >= 4 && _announcedFlags.Add($"STREAK_{_currentLevelId}_{_lockInteractCount / 4}"))
            {
                Say(
                    "Cậu đang thử tổ hợp bằng niềm tin đấy à? Bấm [H] đi, tôi tính đường ngắn nhất rồi đánh dấu cột sáng cho đỡ mất mặt.",
                    CompanionMood.Hint);
                _unmatchedTurnsSinceMatch = 0;
            }
        }

        public void OnAtmMatched(AtmColor color, int matchedSlots, int totalSlots)
        {
            _unmatchedTurnsSinceMatch = 0;
            int remaining = Mathf.Max(0, totalSlots - matchedSlots);
            string vnColor = LockTextLocalizer.ColorToVietnamese(color);
            if (remaining == 0)
            {
                return;
            }

            string template = MatchPraiseLines[_matchPraiseCursor % MatchPraiseLines.Length];
            _matchPraiseCursor++;
            Say(string.Format(template, vnColor, remaining), CompanionMood.Solved);
        }

        public void OnKeycardCollected(IReadOnlyList<string> keycardIds)
        {
            if (keycardIds == null || keycardIds.Count == 0)
            {
                return;
            }

            string latest = keycardIds[keycardIds.Count - 1];
            Say(
                $"Bắt được thẻ từ {latest} rồi! Giờ chạy lại trạm khóa đang niêm phong mà giải mã nốt đi.",
                CompanionMood.Solved,
                urgent: true);
        }

        public void OnLockedDoorBumped(int remainingLocks)
        {
            Say(
                $"Gõ cửa lịch sự phết, tiếc là cổng vẫn khóa bằng {Mathf.Max(1, remainingLocks)} ngàm nữa cơ. Giải nốt khóa đi rồi hãy khoe cơ bắp.",
                CompanionMood.Calm,
                urgent: true);
        }

        public void OnDoorUnlocked()
        {
            if (_announcedFlags.Add($"UNLOCKED_{_currentLevelId}"))
            {
                Say(
                    "Khớp sạch rồi! Cổng thoát hiểm đang trượt mở kia kìa — bước thẳng qua đi, đừng đứng ngắm nữa!",
                    CompanionMood.Solved,
                    urgent: true);
            }
        }

        public string OnBfsHint(GameSession session, string rawHint)
        {
            RoomLevel room = session?.CurrentLevel;
            if (room?.Door != null && room.Door.IsUnlocked)
            {
                Say(
                    "Cửa thoát hiểm mở toang rồi đấy! Tôi vừa bật cột sáng ngay khung cửa — chạy thẳng qua thôi!",
                    CompanionMood.Solved,
                    urgent: true);
                return "DOOR";
            }

            Match keyMatch = Regex.Match(rawHint ?? string.Empty, @"KEY_\d+", RegexOptions.IgnoreCase);
            if (keyMatch.Success)
            {
                string keyId = keyMatch.Value.ToUpperInvariant();
                Say(
                    $"Muốn mở tiếp thì nhặt thẻ từ {keyId} trước đã. Tôi vừa bắn cột sáng đánh dấu vị trí thẻ trên sàn rồi kìa!",
                    CompanionMood.Hint,
                    urgent: true);
                return keyId;
            }

            IAtmDevice targetAtm = FindTargetAtmFromHint(room, rawHint);
            if (targetAtm != null)
            {
                string colorVn = LockTextLocalizer.ColorToVietnamese(targetAtm.Color);
                Say(
                    $"Được rồi, để chuyên gia ra tay: tôi vừa chiếu cột sáng vào trạm Khóa {colorVn} — chạy qua đó bấm [E] đi, bước ngắn nhất đấy!",
                    CompanionMood.Hint,
                    urgent: true);
                return targetAtm.Id;
            }

            string cleaned = LockTextLocalizer.Localize(rawHint ?? string.Empty);
            if (string.IsNullOrWhiteSpace(cleaned))
            {
                Say("Thử mở Sổ tay [J] đối chiếu lại mã cửa xem ngàm nào còn lệch nhé.", CompanionMood.Hint, urgent: true);
            }
            else
            {
                Say($"Theo tôi tính toán nhanh: {cleaned}", CompanionMood.Hint, urgent: true);
            }

            return string.Empty;
        }

        public void OnLaserDeath()
        {
            _wasLaserDeathBeforeRetry = true;
            Say(
                "Ối, nướng chín ngay trên vạch laser... Bấm [R] làm lại đi, lần này đợi tia tắt hẳn rồi hẵng bước nhé!",
                CompanionMood.Alert,
                urgent: true);
        }

        public void OnDroneChase()
        {
            if (Time.unscaledTime - _lastChatTime > 8f)
            {
                Say(
                    "Drone tuần tra thấy cậu rồi kìa! Nấp hoặc né khỏi vùng quét đỏ của nó ngay đi!",
                    CompanionMood.Alert,
                    urgent: true);
            }
        }

        public void OnDroneCaught(int penaltySeconds)
        {
            Say(
                $"Bị Drone tóm sống! Hệ thống vừa trừ mất {penaltySeconds} giây của cậu rồi — chạy lẹ lên!",
                CompanionMood.Alert,
                urgent: true);
        }

        public void OnTick(float dt, float remainingSeconds, int matchedCount, bool hasRadio)
        {
            _sectorElapsed += dt;

            if (!hasRadio)
            {
                if (_sectorElapsed > 0.85f)
                {
                    OnNeedRadioFirst();
                }
                return;
            }

            if (string.Equals(_currentLevelId, "LV01", StringComparison.OrdinalIgnoreCase) &&
                _sectorElapsed > 26f &&
                matchedCount == 0 &&
                _announcedFlags.Add("LV01_NUDGE"))
            {
                Say(
                    "Cậu đi dạo tham quan đấy à? Nếu lười suy nghĩ thì bấm [H] đi, tôi đánh dấu thẳng trạm cần xoay cho.",
                    CompanionMood.Hint);
            }

            if (remainingSeconds <= 25f && remainingSeconds > 1f && _announcedFlags.Add($"LOW_TIME_{_currentLevelId}"))
            {
                Say(
                    "Còn chưa tới 25 giây nữa là phòng khóa chết đấy! Nhanh tay lên cậu ơi, bí quá thì nhấn [H] ngay!",
                    CompanionMood.Alert,
                    urgent: true);
            }
        }

        private static IAtmDevice FindTargetAtmFromHint(RoomLevel room, string rawHint)
        {
            if (room == null) return null;

            Match atmMatch = Regex.Match(rawHint ?? string.Empty, @"ATM_[A-Z0-9_]+", RegexOptions.IgnoreCase);
            if (atmMatch.Success)
            {
                IAtmDevice byId = room.GetAtmById(atmMatch.Value.ToUpperInvariant());
                if (byId != null) return byId;
            }

            AtmColor? hintedColor = ExtractTargetAtmColor(rawHint);
            if (hintedColor.HasValue)
            {
                for (int i = 0; i < room.Atms.Count; i++)
                {
                    IAtmDevice atm = room.Atms[i];
                    if (atm != null && atm.Color == hintedColor.Value)
                    {
                        return atm;
                    }
                }
            }

            for (int i = 0; i < room.Atms.Count; i++)
            {
                IAtmDevice atm = room.Atms[i];
                if (atm == null) continue;
                int idx = atm.PrimarySlotIndex;
                if (idx >= 0 && idx < room.ShapeSlots.Count && !room.ShapeSlots[idx].IsMatched)
                {
                    return atm;
                }
            }

            return null;
        }

        private static AtmColor? ExtractTargetAtmColor(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return null;
            string upper = raw.ToUpperInvariant();
            if (upper.Contains("GREEN") || upper.Contains("XANH LÁ")) return AtmColor.Green;
            if (upper.Contains("RED") || upper.Contains("ĐỎ")) return AtmColor.Red;
            if (upper.Contains("PURPLE") || upper.Contains("TÍM")) return AtmColor.Purple;
            if (upper.Contains("YELLOW") || upper.Contains("VÀNG")) return AtmColor.Yellow;
            if (upper.Contains("CYAN") || upper.Contains("XANH LAM")) return AtmColor.Cyan;
            return null;
        }

        private static string ShapeToVietnamese(ShapeType shape)
        {
            switch (shape)
            {
                case ShapeType.Cube: return "Khối vuông (Cube)";
                case ShapeType.Sphere: return "Khối cầu (Sphere)";
                case ShapeType.Cylinder: return "Ống trụ (Cylinder)";
                case ShapeType.Capsule: return "Viên nhộng (Capsule)";
                default: return shape.ToString();
            }
        }

        private void Say(string text, CompanionMood mood, bool urgent = false)
        {
            if (_chatView == null || string.IsNullOrWhiteSpace(text))
            {
                return;
            }

            _lastChatTime = Time.unscaledTime;
            _chatView.EnqueueCompanionMessage(CompanionSpeaker, text, mood, urgent);
        }

        private void SayStatic(string text, bool urgent = false)
        {
            if (_chatView == null || string.IsNullOrWhiteSpace(text))
            {
                return;
            }

            _lastChatTime = Time.unscaledTime;
            _chatView.EnqueueCompanionMessage(StaticSpeaker, text, CompanionMood.StaticSignal, urgent);
        }
    }
}
