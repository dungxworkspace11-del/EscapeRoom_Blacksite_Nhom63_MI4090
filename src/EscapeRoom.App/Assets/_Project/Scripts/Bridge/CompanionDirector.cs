using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using EscapeRoom.App.UI;
using EscapeRoom.Core.Devices;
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

        private static readonly string[] LaserDeathQuips =
        {
            "Ối, nướng chín ngay trên vạch laser... Nhớ canh đèn trụ chớp vàng rồi đợi tia tắt hẳn hẵng bước nhé!",
            "Chạm tia laser ở mức năng lượng này là bay màu ngay — bấm [R] làm lại, đừng vội qua khi đèn trụ đang nhấp nháy sạc!",
            "Tôi đã bảo tia laser ở đây chớp tắt rất đều mà... Đứng ngoài vạch cảnh báo, đợi tia tắt hẳn rồi chạy thẳng qua!"
        };

        private readonly RadioCommsView _chatView;
        private readonly Action<string, string> _onMessageSpoken;
        private readonly HashSet<string> _campaignFlags = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _sectorFlags = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, float> _lastAtmHintTimes = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);

        private string _currentLevelId = string.Empty;
        private float _sectorElapsed;
        private float _lastChatTime = -99f;
        private int _matchPraiseCursor;
        private int _laserDeathCursor;
        private int _lockInteractCount;
        private int _unmatchedTurnsSinceMatch;
        private bool _wasLaserDeathBeforeRetry;
        private bool _hasReadCurrentTerminal;

        public bool HasReadCurrentTerminal => _hasReadCurrentTerminal;

        public CompanionDirector(RadioCommsView chatView, Action<string, string> onMessageSpoken = null)
        {
            _chatView = chatView;
            _onMessageSpoken = onMessageSpoken;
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
            _hasReadCurrentTerminal = GameLaunchContext.IsLevelHacked(_currentLevelId);
            _sectorFlags.Clear();
            _lastAtmHintTimes.Clear();

            if (!hasRadio)
            {
                return;
            }

            if (_wasLaserDeathBeforeRetry)
            {
                _wasLaserDeathBeforeRetry = false;
                Say(
                    GameTextCatalog.GetKaiLine("RetryAfterLaser",
                        "Chà, vừa bị nướng chín một lần rồi rút kinh nghiệm chưa? Thấy đèn trụ chớp vàng là sắp bật tia đấy — đợi tắt hẳn rồi giữ [Shift] chạy qua cho gọn!"),
                    CompanionMood.Hint,
                    urgent: true);
                return;
            }

            string fallbackIntro = lore != null && !string.IsNullOrWhiteSpace(lore.RadioIntro)
                ? lore.RadioIntro
                : GameTextCatalog.GetKaiFormat("FallbackSectorIntro",
                    "Kênh liên lạc ổn định tại {0}. Hãy tìm máy tính trong phòng và nhấn [E] để tôi hack lấy mã cửa nhé!",
                    dto.LevelId);

            string intro = !string.Equals(_currentLevelId, "LV01", StringComparison.OrdinalIgnoreCase)
                ? GameTextCatalog.GetLevelRoomIntro(_currentLevelId, fallbackIntro)
                : fallbackIntro;

            Say(intro, CompanionMood.Calm, urgent: true);

            string chapterTip = GetChapterMechanicQuip(_currentLevelId);
            if (!string.IsNullOrEmpty(chapterTip) && _campaignFlags.Add($"INTRO_TIP_{_currentLevelId}"))
            {
                Say(chapterTip, CompanionMood.Hint, urgent: false);
            }
        }

        public void OnNeedRadioFirst()
        {
            if (_sectorFlags.Add("LV01_STATIC_CALL"))
            {
                SayStatic(
                    GameTextCatalog.GetKaiLine("NeedRadioFirst",
                        "Rè... Alo? Đối tượng vừa tỉnh dậy kia — đừng đứng ngắm tường nữa, lại chiếc bàn dưới đèn vàng bên trái bấm [E] nhặt bộ đàm lên giùm tôi cái!"),
                    urgent: true);
            }
        }

        public void OnHintPressedWithoutRadio()
        {
            SayStatic(
                GameTextCatalog.GetKaiLine("HintWithoutRadio",
                    "Rè... Cậu đang nói chuyện với không khí đấy à? Ra thùng phuy có đèn vàng bên phải nhặt bộ đàm [E] trước rồi mới bấm [H] gọi tôi được chứ!"),
                urgent: true);
        }

        public void OnHintWithoutHack()
        {
            Say(
                GameTextCatalog.GetKaiLine("HintWithoutHack",
                    "Tôi chưa hack được máy tính của phòng này nên chưa có dữ liệu để chỉ đường cho cậu đâu. Tôi vừa đánh dấu vị trí chiếc máy tính, cậu tới bấm [E] trước đã nhé."),
                CompanionMood.Hint,
                urgent: true);
        }

        public void OnPhoneLockedNeedRadio()
        {
            SayStatic(
                GameTextCatalog.GetKaiLine("PhoneLockedNeedRadio",
                    "Rè... Cậu chưa nhặt chiếc Walkie-Phone trên bàn bên trái mà! Lại gần bàn bấm [E] nhặt lên trước đã."),
                urgent: true);
        }

        public void OnComputerNeedsRadioFirst()
        {
            SayStatic(
                GameTextCatalog.GetKaiLine("NeedRadioFirst",
                    "Rè... Nhặt chiếc Walkie-Phone trên bàn bên trái [E] trước đi — không có bộ đàm tôi không hack máy tính giùm cậu được đâu!"),
                urgent: true);
        }

        public void OnWalkieTalkiePickedUp(LevelDataDto dto, LevelLoreEntry lore)
        {
            _campaignFlags.Add("LV01_RADIO_ONLINE");
            Say(
                GameTextCatalog.GetKaiLine("WalkiePickedUpLine1",
                    "A, tín hiệu nét căng rồi! Tôi là K.A.I — bộ não duy nhất còn lành lặn trong cái ổ chuột này. Đi bằng WASD, giữ [Shift] để chạy nhanh, [F] bật đèn pin, [V] đổi góc nhìn nhé."),
                CompanionMood.Solved,
                urgent: true);

            Say(
                GameTextCatalog.GetKaiLine("WalkiePickedUpLine2",
                    "Lại gần chiếc máy tính ngay trên bàn và bấm [E] đi — để tôi hack vào mạng lưới cơ sở lấy cẩm nang thoát hiểm và mã cửa cho cậu!"),
                CompanionMood.Hint,
                urgent: false);
        }

        public void OnComputerHacked(string levelId, bool isFirstRoom1Hack)
        {
            _hasReadCurrentTerminal = true;
            _sectorFlags.Add("TERM_READ");

            if (isFirstRoom1Hack)
            {
                Say(
                    GameTextCatalog.GetKaiLine("ComputerHackedRoom1",
                        "Xong! Tôi đã hack xong mạng nội bộ Phòng 1 — cẩm nang thoát hiểm và mã cửa đã đồng bộ vào Điện thoại [J]. Cứ bấm [J] bất cứ lúc nào để xem lại nhé!"),
                    CompanionMood.Solved,
                    urgent: true);
            }
            else
            {
                Say(
                    GameTextCatalog.GetKaiFormat("ComputerHackedGeneric",
                        "Đã giải mã xong dữ liệu phân khu {0}! Mã cửa và tệp hồ sơ đã đồng bộ thẳng vào Điện thoại [J].",
                        string.IsNullOrWhiteSpace(levelId) ? _currentLevelId : levelId),
                    CompanionMood.Solved,
                    urgent: true);
            }
        }

        public void OnTerminalRead()
        {
            if (!_hasReadCurrentTerminal)
            {
                _hasReadCurrentTerminal = true;
                if (_sectorFlags.Add("TERM_READ"))
                {
                    Say(
                        GameTextCatalog.GetKaiLine("TerminalRead",
                            "Tốt, dữ liệu mã khóa đã chép thẳng vào Điện thoại [J] rồi đấy. Lại gần từng trạm khóa, màn hình máy và tôi sẽ báo rõ hình hiện tại để cậu xoay chuẩn không cần chạy qua chạy lại!"),
                        CompanionMood.Hint);
                }
            }
        }

        public void OnJournalOpened()
        {
            if (!_hasReadCurrentTerminal && GameLaunchContext.IsLevelHacked(_currentLevelId))
            {
                _hasReadCurrentTerminal = true;
            }
        }

        public void OnClueBoardEntered()
        {
            if (!_hasReadCurrentTerminal && _sectorFlags.Add("CLUE_ENTERED"))
            {
                Say(
                    GameTextCatalog.GetKaiLine("ClueBoardEntered",
                        "Đó là máy trạm dữ liệu phân khu. Bấm [E] kiểm tra màn hình xem K để lại mật mã mở cổng gì nào."),
                    CompanionMood.Hint);
            }
        }

        public void OnAtmUnlocked(string atmColorVn, string keycardId)
        {
            Say(
                GameTextCatalog.GetKaiFormat("AtmUnlocked",
                    "Quẹt thẻ {0} mở niêm phong Khóa {1} thành công! Bấm [E] thêm phát nữa để bắt đầu xoay ngàm nhé.",
                    keycardId, atmColorVn),
                CompanionMood.Solved,
                urgent: true);
        }

        public void OnLinkedLockTriggered(string atmId, IReadOnlyList<int> affectedSlots)
        {
            if (affectedSlots == null || affectedSlots.Count <= 1)
            {
                return;
            }

            if (_sectorFlags.Add($"LINKED_WARN_{atmId}"))
            {
                Say(
                    GameTextCatalog.GetKaiFormat("LinkedLockWarn",
                        "Khoan, thấy đồng thời {0} cột cùng nhảy không? Trạm này bị đấu dây liên kết đấy — chỉnh nó khớp trước rồi hẵng qua trạm đơn!",
                        affectedSlots.Count),
                    CompanionMood.Hint);
            }
        }

        public string GetLaserDeathQuip()
        {
            string[] lines = GameTextCatalog.GetKaiArray("LaserDeathQuips", LaserDeathQuips);
            string quip = lines[_laserDeathCursor % lines.Length];
            _laserDeathCursor++;
            return quip;
        }

        public void OnAtmProximity(GameSession session, string atmId, bool isInRange, bool isLocked, string requiredKeycardId)
        {
            if (!isInRange || string.IsNullOrEmpty(atmId))
            {
                return;
            }

            if (isLocked)
            {
                if (_sectorFlags.Add($"LOCKED_{atmId}"))
                {
                    Say(
                        GameTextCatalog.GetKaiFormat("AtmLockedNeedKey",
                            "Ê khoan, trạm này khóa cứng bằng giao thức an ninh rồi — nó đòi thẻ từ {0}. Đi loanh quanh nhặt thẻ phát sáng vàng trước đi.",
                            requiredKeycardId),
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

            bool isHacked = _hasReadCurrentTerminal || GameLaunchContext.IsLevelHacked(_currentLevelId);
            if (!isHacked)
            {
                if (_sectorFlags.Add("UNREAD_AT_LOCK"))
                {
                    Say(
                        GameTextCatalog.GetKaiLine("UnreadAtLock",
                            "Tôi chưa hack máy tính của phòng này nên chưa biết mã cửa cần hình gì đâu. Cậu tìm chiếc máy tính bấm [E] để tôi giải mã trước, rồi tôi mới hỗ trợ cậu xoay khóa được."),
                        CompanionMood.Calm,
                        urgent: true);
                    _lastAtmHintTimes[atmId] = now;
                }
                return;
            }

            IReadOnlyList<int> affected = atm.AffectedSlotIndices;
            bool isLinked = affected != null && affected.Count > 1;
            string colorVn = LockTextLocalizer.ColorToVietnamese(atm.Color);

            if (isLinked)
            {
                bool allMatched = true;
                var parts = new List<string>(affected.Count);
                for (int i = 0; i < affected.Count; i++)
                {
                    int idx = affected[i];
                    if (idx < 0 || idx >= room.ShapeSlots.Count) continue;
                    ShapeSlot s = room.ShapeSlots[idx];
                    if (!s.IsMatched) allMatched = false;
                    string sColor = LockTextLocalizer.ColorToVietnamese(s.Color);
                    parts.Add($"{sColor}: {ShapeToShortVietnamese(s.CurrentShape)}->{ShapeToShortVietnamese(s.TargetShape)}");
                }

                if (allMatched)
                {
                    Say(
                        GameTextCatalog.GetKaiFormat("LinkedAllMatched",
                            "Trạm liên kết {0} đã khớp sạch cả {1} cột rồi — đừng bấm [E] thêm kẻo lệch cả dây!",
                            colorVn, affected.Count),
                        CompanionMood.Solved);
                }
                else
                {
                    Say(
                        GameTextCatalog.GetKaiFormat("LinkedPrompt",
                            "Trạm {0} nối dây {1} cột ({2}). Nhớ xoay trạm nối dây này trước rồi mới chỉnh trạm đơn!",
                            colorVn, affected.Count, string.Join(" | ", parts)),
                        CompanionMood.Hint);
                }

                _lastAtmHintTimes[atmId] = now;
                return;
            }

            int slotIdx = atm.PrimarySlotIndex;
            if (slotIdx >= 0 && slotIdx < room.ShapeSlots.Count)
            {
                var slot = room.ShapeSlots[slotIdx];
                string curShapeVn = ShapeToVietnamese(slot.CurrentShape);
                string targetShapeVn = ShapeToVietnamese(slot.TargetShape);

                if (slot.IsMatched)
                {
                    Say(
                        GameTextCatalog.GetKaiFormat("SingleAlreadyMatched",
                            "Khoan tay! Ngàm {0} đã khớp chuẩn {1} rồi — cậu mà bấm [E] thêm phát nữa là tự phá công sức của mình đấy.",
                            colorVn, targetShapeVn),
                        CompanionMood.Solved);
                }
                else
                {
                    Say(
                        GameTextCatalog.GetKaiFormat("SingleNeedRotate",
                            "Trạm {0} đang là {1}, nhưng máy trạm ghi cổng cần {2}. Bấm [E] xoay tiếp đi nào, dễ ợt mà!",
                            colorVn, curShapeVn, targetShapeVn),
                        CompanionMood.Hint);
                }
                _lastAtmHintTimes[atmId] = now;
            }
        }

        public void OnShapeChanged(int slotIndex)
        {
            _lockInteractCount++;
            _unmatchedTurnsSinceMatch++;

            bool isHacked = _hasReadCurrentTerminal || GameLaunchContext.IsLevelHacked(_currentLevelId);
            if (!isHacked)
            {
                if (_unmatchedTurnsSinceMatch >= 4 && _sectorFlags.Add($"UNHACKED_STREAK_{_lockInteractCount / 4}"))
                {
                    Say(
                        GameTextCatalog.GetKaiLine("UnreadAtLock",
                            "Tôi chưa hack máy tính của phòng này nên chưa biết mã cửa cần hình gì đâu. Cậu tìm chiếc máy tính bấm [E] để tôi giải mã trước, rồi tôi mới hỗ trợ cậu xoay khóa được."),
                        CompanionMood.Calm);
                    _unmatchedTurnsSinceMatch = 0;
                }
                return;
            }

            if (_unmatchedTurnsSinceMatch >= 4 && _sectorFlags.Add($"STREAK_{_lockInteractCount / 4}"))
            {
                Say(
                    GameTextCatalog.GetKaiLine("RandomClickingMock",
                        "Cậu đang thử tổ hợp bằng niềm tin đấy à? Bấm [H] đi, tôi tính đường ngắn nhất rồi đánh dấu cột sáng cho đỡ mất mặt."),
                    CompanionMood.Hint);
                _unmatchedTurnsSinceMatch = 0;
            }
        }

        public void OnAtmMatched(AtmColor color, int matchedSlots, int totalSlots)
        {
            _unmatchedTurnsSinceMatch = 0;
            if (!_hasReadCurrentTerminal && !GameLaunchContext.IsLevelHacked(_currentLevelId))
            {
                return;
            }

            int remaining = Mathf.Max(0, totalSlots - matchedSlots);
            string vnColor = LockTextLocalizer.ColorToVietnamese(color);
            if (remaining == 0)
            {
                return;
            }

            string[] lines = GameTextCatalog.GetKaiArray("MatchPraiseLines", MatchPraiseLines);
            string template = lines[_matchPraiseCursor % lines.Length];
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
                GameTextCatalog.GetKaiFormat("KeycardCollected",
                    "Bắt được thẻ từ {0} rồi! Giờ chạy lại trạm khóa đang niêm phong mà giải mã nốt đi.",
                    latest),
                CompanionMood.Solved,
                urgent: true);
        }

        public void OnLockedDoorBumped(int remainingLocks)
        {
            Say(
                GameTextCatalog.GetKaiFormat("LockedDoorBumped",
                    "Gõ cửa lịch sự phết, tiếc là cổng vẫn khóa bằng {0} ngàm nữa cơ. Giải nốt khóa đi rồi hãy khoe cơ bắp.",
                    Mathf.Max(1, remainingLocks)),
                CompanionMood.Calm,
                urgent: true);
        }

        public void OnDoorUnlocked()
        {
            if (_sectorFlags.Add("UNLOCKED"))
            {
                string msg = string.Equals(_currentLevelId, "LV10", StringComparison.OrdinalIgnoreCase)
                    ? GameTextCatalog.GetKaiLine("DoorUnlockedFinal",
                        "Lõi MNEMOS đã sập hoàn toàn! Cổng ánh sáng phía trước đang mở toang — bước thẳng qua đi, cậu tự do rồi!")
                    : GameTextCatalog.GetKaiLine("DoorUnlockedNormal",
                        "Khớp sạch rồi! Cổng thoát hiểm đang trượt mở kia kìa — bước thẳng qua đi, đừng đứng ngắm nữa!");
                Say(msg, CompanionMood.Solved, urgent: true);
            }
        }

        public string OnBfsHint(GameSession session, string rawHint)
        {
            RoomLevel room = session?.CurrentLevel;
            if (room?.Door != null && room.Door.IsUnlocked)
            {
                Say(
                    GameTextCatalog.GetKaiLine("HintDoorOpen",
                        "Cửa thoát hiểm mở toang rồi đấy! Tôi vừa bật cột sáng ngay khung cửa — chạy thẳng qua thôi!"),
                    CompanionMood.Solved,
                    urgent: true);
                return "DOOR";
            }

            Match keyMatch = Regex.Match(rawHint ?? string.Empty, @"KEY_\d+", RegexOptions.IgnoreCase);
            if (keyMatch.Success)
            {
                string keyId = keyMatch.Value.ToUpperInvariant();
                Say(
                    GameTextCatalog.GetKaiFormat("HintNeedKey",
                        "Muốn mở tiếp thì nhặt thẻ từ {0} trước đã. Tôi vừa bắn cột sáng đánh dấu vị trí thẻ trên sàn rồi kìa!",
                        keyId),
                    CompanionMood.Hint,
                    urgent: true);
                return keyId;
            }

            IAtmDevice targetAtm = FindTargetAtmFromHint(room, rawHint);
            if (targetAtm != null)
            {
                string colorVn = LockTextLocalizer.ColorToVietnamese(targetAtm.Color);
                Say(
                    GameTextCatalog.GetKaiFormat("HintTargetAtm",
                        "Được rồi, để chuyên gia ra tay: tôi vừa chiếu cột sáng vào trạm Khóa {0} — chạy qua đó bấm [E] đi, bước ngắn nhất đấy!",
                        colorVn),
                    CompanionMood.Hint,
                    urgent: true);
                return targetAtm.Id;
            }

            string cleaned = LockTextLocalizer.Localize(rawHint ?? string.Empty);
            if (string.IsNullOrWhiteSpace(cleaned))
            {
                Say(GameTextCatalog.GetKaiLine("HintFallbackEmpty",
                    "Thử mở Điện thoại [J] đối chiếu lại mã cửa xem ngàm nào còn lệch nhé."), CompanionMood.Hint, urgent: true);
            }
            else
            {
                Say(GameTextCatalog.GetKaiFormat("HintFallbackText", "Theo tôi tính toán nhanh: {0}", cleaned),
                    CompanionMood.Hint, urgent: true);
            }

            return string.Empty;
        }

        public void OnLaserDeath()
        {
            _wasLaserDeathBeforeRetry = true;
            Say(GetLaserDeathQuip(), CompanionMood.Alert, urgent: true);
        }

        public void OnDroneChase()
        {
            if (Time.unscaledTime - _lastChatTime > 8f)
            {
                Say(
                    GameTextCatalog.GetKaiLine("DroneChase",
                        "Drone tuần tra thấy cậu rồi kìa! Giữ [Shift] chạy cắt góc khỏi vùng quét đỏ của nó ngay đi!"),
                    CompanionMood.Alert,
                    urgent: true);
            }
        }

        public void OnDroneCaught(int penaltySeconds)
        {
            Say(
                GameTextCatalog.GetKaiFormat("DroneCaught",
                    "Bị Drone tóm sống! Hệ thống vừa trừ mất {0} giây của cậu rồi — giữ [Shift] chạy lẹ lên!",
                    penaltySeconds),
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
                (_hasReadCurrentTerminal || GameLaunchContext.IsLevelHacked("LV01")) &&
                _sectorElapsed > 26f &&
                matchedCount == 0 &&
                _sectorFlags.Add("LV01_NUDGE"))
            {
                Say(
                    GameTextCatalog.GetKaiLine("IdleNudgeLv01",
                        "Cậu đi dạo tham quan đấy à? Nếu lười suy nghĩ thì bấm [H] đi, tôi đánh dấu thẳng trạm cần xoay cho."),
                    CompanionMood.Hint);
            }

            if (remainingSeconds <= 25f && remainingSeconds > 1f && _sectorFlags.Add("LOW_TIME"))
            {
                Say(
                    GameTextCatalog.GetKaiLine("LowTimeWarning",
                        "Còn chưa tới 25 giây nữa là phòng khóa chết đấy! Nhanh tay lên cậu ơi, bí quá thì nhấn [H] ngay!"),
                    CompanionMood.Alert,
                    urgent: true);
            }
        }

        private static string GetChapterMechanicQuip(string levelId)
        {
            if (string.IsNullOrWhiteSpace(levelId)) return string.Empty;
            string fallback = string.Empty;
            switch (levelId.Trim().ToUpperInvariant())
            {
                case "LV02":
                    fallback = "Mẹo nhỏ: ở buồng khử trùng này đám kỹ sư cắm lộn dây rồi — trạm bên trái có khi lại xoay cột bên phải, nhớ đối chiếu theo MÀU nhé!";
                    break;
                case "LV05":
                    fallback = "Nhắc lại quy tắc vàng phòng mạch điện: xử lý trạm có dấu LIÊN KẾT trước, rồi mới sang trạm đơn đỡ công làm lại.";
                    break;
                case "LV06":
                    fallback = "Từ khoang ngủ đông này trở đi, ổ khóa mở thêm hình thứ 4 là Viên nhộng (Capsule) — đừng ngạc nhiên khi xoay thấy nó nhé.";
                    break;
                case "LV08":
                    fallback = "Con Drone ở trạm an ninh mới ở chế độ tuần tra nhẹ thôi — vòng tròn dưới sàn là tầm quét 3.8m của nó, chờ nó lệch sang cánh kia rồi hãy chạy qua!";
                    break;
                case "LV09":
                    fallback = "Coi chừng! Con Hunter ở kho lưu trữ dùng thuật toán A* biết đuổi vòng qua tường khi bạn lọt vào vòng quét 4.4m — giữ [Shift] chạy thoát ra ngoài vòng là nó tự bỏ cuộc!";
                    break;
                case "LV10":
                    fallback = "Trận cuối Lõi MNEMOS rồi: 2 thẻ từ, 2 hàng rào laser, 2 Drone và 5 ngàm khóa. Bình tĩnh từng cánh một — tôi đánh dấu [H] phụ cậu bất cứ lúc nào!";
                    break;
            }
            return GameTextCatalog.GetChapterTip(levelId, fallback);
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
                IReadOnlyList<int> affected = atm.AffectedSlotIndices;
                if (affected != null && affected.Count > 0)
                {
                    for (int s = 0; s < affected.Count; s++)
                    {
                        int idx = affected[s];
                        if (idx >= 0 && idx < room.ShapeSlots.Count && !room.ShapeSlots[idx].IsMatched)
                        {
                            return atm;
                        }
                    }
                }
                else
                {
                    int idx = atm.PrimarySlotIndex;
                    if (idx >= 0 && idx < room.ShapeSlots.Count && !room.ShapeSlots[idx].IsMatched)
                    {
                        return atm;
                    }
                }
            }

            return null;
        }

        private static string ShapeToShortVietnamese(ShapeType shape)
        {
            switch (shape)
            {
                case ShapeType.Cube: return "Vuông";
                case ShapeType.Sphere: return "Cầu";
                case ShapeType.Cylinder: return "Trụ";
                case ShapeType.Capsule: return "Nhộng";
                default: return shape.ToString();
            }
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
            string speaker = GameTextCatalog.GetGlobalUi("CompanionSpeaker", CompanionSpeaker);
            _chatView.EnqueueCompanionMessage(speaker, text, mood, urgent);
            _onMessageSpoken?.Invoke(speaker, text);
        }

        private void SayStatic(string text, bool urgent = false)
        {
            if (_chatView == null || string.IsNullOrWhiteSpace(text))
            {
                return;
            }

            _lastChatTime = Time.unscaledTime;
            string speaker = GameTextCatalog.GetGlobalUi("StaticSpeaker", StaticSpeaker);
            _chatView.EnqueueCompanionMessage(speaker, text, CompanionMood.StaticSignal, urgent);
            _onMessageSpoken?.Invoke(speaker, text);
        }
    }
}
