import type { ChannelPieSlice } from '@/api/financeApi'

interface FinancePieChartProps {
  slices: ChannelPieSlice[]
  totalSpent: number
  title: string
}

const formatVnd = (n: number) => `${Math.round(n).toLocaleString('vi-VN')} đ`

export function FinancePieChart({ slices, totalSpent, title }: FinancePieChartProps) {
  const radius = 56
  const circumference = 2 * Math.PI * radius
  let cumulativePercent = 0

  return (
    <div className="rounded-2xl border border-slate-800 bg-slate-900/90 p-4 space-y-4">
      <div className="flex items-center justify-between">
        <h3 className="text-xs sm:text-sm font-black text-white uppercase tracking-wide">{title}</h3>
        <span className="text-xs font-bold text-teal-400">{formatVnd(totalSpent)}</span>
      </div>

      {slices.length === 0 || totalSpent <= 0 ? (
        <div className="py-8 text-center text-xs text-slate-400">
          Chưa có dữ liệu chi tiêu để vẽ biểu đồ.
        </div>
      ) : (
        <div className="flex flex-col sm:flex-row items-center gap-5">
          {/* SVG Donut Chart */}
          <div className="relative w-36 h-36 shrink-0 flex items-center justify-center">
            <svg viewBox="0 0 140 140" className="w-full h-full -rotate-90">
              <circle cx="70" cy="70" r={radius} fill="none" stroke="#1e293b" strokeWidth="20" />
              {slices.map((slice) => {
                const dashLength = (slice.percentage / 100) * circumference
                const dashOffset = -(cumulativePercent / 100) * circumference
                cumulativePercent += slice.percentage
                return (
                  <circle
                    key={slice.channelId}
                    cx="70"
                    cy="70"
                    r={radius}
                    fill="none"
                    stroke={slice.color}
                    strokeWidth="20"
                    strokeDasharray={`${dashLength} ${circumference}`}
                    strokeDashoffset={dashOffset}
                  />
                )
              })}
            </svg>
            <div className="absolute inset-0 flex flex-col items-center justify-center text-center pointer-events-none px-2">
              <span className="text-[10px] text-slate-400 font-semibold">Tổng Chi</span>
              <span className="text-[11px] font-black text-white leading-tight">
                {totalSpent >= 1_000_000
                  ? `${(totalSpent / 1_000_000).toLocaleString('vi-VN', { maximumFractionDigits: 1 })} Tr`
                  : totalSpent.toLocaleString('vi-VN')}
              </span>
            </div>
          </div>

          {/* Legend */}
          <div className="flex-1 w-full space-y-2">
            {slices.map((s) => (
              <div key={s.channelId} className="flex items-center justify-between gap-2 text-xs">
                <div className="flex items-center gap-2 min-w-0">
                  <span
                    className="w-3 h-3 rounded-full shrink-0"
                    style={{ backgroundColor: s.color }}
                  />
                  <span className="font-bold text-slate-200 truncate">{s.channelName}</span>
                  <span className="text-[10px] text-slate-400 shrink-0">({s.billCount} bill)</span>
                </div>
                <div className="text-right shrink-0">
                  <span className="font-bold text-white">{s.totalAmount.toLocaleString('vi-VN')} đ</span>
                  <span className="ml-1.5 text-[10px] text-teal-400 font-semibold">{s.percentage}%</span>
                </div>
              </div>
            ))}
          </div>
        </div>
      )}
    </div>
  )
}
