using System;
using QuanLySanCauLong.BUS;

namespace QuanLySanCauLong.Helpers
{
    internal static class BookingRules
    {
        internal static void ValidateInterval(DateTime start, DateTime end, DateTime now, bool future, OperatingHours hours)
        {
            if (hours.Closed || end <= start || start.Date != end.Date ||
                start.TimeOfDay < hours.Open || end.TimeOfDay > hours.Close ||
                (start.TimeOfDay-hours.Open).Ticks % hours.Step.Ticks != 0 || end-start < hours.Step ||
                start.Second != 0 || end.Second != 0)
                throw new InvalidOperationException("Khoảng đặt không phù hợp giờ hoạt động hoặc bước đặt của ngày đã chọn.");
            if (future && start < now) throw new InvalidOperationException("Không thể đặt hoặc dời lịch về thời điểm đã qua.");
        }

        internal static DateTime BillableEnd(DateTime start, DateTime end, OperatingHours hours)
        {
            if (!hours.RoundUp) return end;
            long steps = (long)Math.Ceiling((end-start).Ticks/(decimal)hours.Step.Ticks);
            var rounded = start.AddTicks(steps * hours.Step.Ticks);
            if (rounded.Date != start.Date || rounded.TimeOfDay > hours.Close)
                throw new InvalidOperationException("Giờ sau làm tròn vượt giờ đóng cửa.");
            return rounded;
        }

        internal static void ValidateCheckIn(DateTime start,DateTime end,DateTime now)
        {
            if (now.Date!=start.Date)
                throw new InvalidOperationException("Chỉ xác nhận khách đến trong ngày đặt.");
            if (now<start)
                throw new InvalidOperationException("Chưa đến giờ nhận sân. Có thể dời lịch nếu sân trống.");
            if (now>=end)
                throw new InvalidOperationException("Đã hết giờ của phiếu. Hủy lịch hoặc tạo phiếu mới theo đối soát.");
        }

        internal static bool Overlaps(DateTime start, DateTime end, DateTime otherStart, DateTime otherEnd)
            => start < otherEnd && end > otherStart;

        internal static decimal Hours(DateTime start, DateTime end) => (end.Ticks - start.Ticks) / (decimal)TimeSpan.TicksPerHour;

        internal static decimal Total(DateTime start, DateTime end, decimal rate)
            => decimal.Round(Hours(start, end) * rate, 0, MidpointRounding.AwayFromZero);
    }
}
