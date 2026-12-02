import { useState, useEffect, useMemo } from 'react'
import {
  Wallet,
  Plus,
  Trash2,
  RotateCcw,
  CheckCircle2,
  Store,
  Calendar,
  PieChart as PieChartIcon,
  History,
  Settings,
  Upload,
  AlertCircle,
  Lock,
  KeyRound,
  ArrowRight,
  LogOut,
  Edit2,
  Pencil,
  X,
  TrendingDown,
  BadgePercent,
} from 'lucide-react'
import { useAuth } from '@/hooks/useAuth'
import {
  financeApi,
  type FinanceOverviewResponse,
  type FinanceChannel,
  type FinanceStore,
  type FinanceBill,
} from '@/api/financeApi'
import { compressImage } from '@/utils/imageCompressor'
import { FinancePieChart } from '@/components/finance/FinancePieChart'
import { cn } from '@/utils/cn'

const getTodayVn = () => {
  const now = new Date(Date.now() + 7 * 3600 * 1000)
  return now.toISOString().slice(0, 10)
}

const fmtVnd = (n?: number | null) => `${Math.round(n || 0).toLocaleString('vi-VN')} đ`

const parseDigits = (val: string) => {
  const digits = val.replace(/\D/g, '')
  return digits ? parseInt(digits, 10) : 0
}

export function Admin02Page() {
  const { user, login, logout, isLoading: authLoading } = useAuth()

  // Admin Login Gate (reuse same admin credentials as /admin)
  const [username, setUsername] = useState('')
  const [password, setPassword] = useState('')
  const [loginErr, setLoginErr] = useState('')
  const [isLoggingIn, setIsLoggingIn] = useState(false)

  // Date & Data State
  const [selectedDate, setSelectedDate] = useState(getTodayVn)
  const [selectedMonth, setSelectedMonth] = useState(() => getTodayVn().slice(0, 7))
  const [overview, setOverview] = useState<FinanceOverviewResponse | null>(null)
  const [loading, setLoading] = useState(false)
  const [chartMode, setChartMode] = useState<'day' | 'month'>('month')
  const [discountFilterMode, setDiscountFilterMode] = useState<'day' | 'month'>('day')
  const [activeTab, setActiveTab] = useState<'ledger' | 'history' | 'catalog'>('ledger')

  // Partial Capital Recovery Modal State
  const [recoverBillTarget, setRecoverBillTarget] = useState<FinanceBill | null>(null)
  const [recoverAmountInput, setRecoverAmountInput] = useState('')
  const [recoverSubmitting, setRecoverSubmitting] = useState(false)

  // Discount Collection & Note Modal State
  const [billListFilter, setBillListFilter] = useState<'day' | 'pending_discount'>('day')
  const [discountNoteTarget, setDiscountNoteTarget] = useState<FinanceBill | null>(null)
  const [discountNoteInput, setDiscountNoteInput] = useState('')
  const [discountNoteSaving, setDiscountNoteSaving] = useState(false)

  // Other Expenses (Chi phí khác trừ vốn)
  const [otherAmountInput, setOtherAmountInput] = useState('')
  const [otherNoteInput, setOtherNoteInput] = useState('')
  const [creatingOther, setCreatingOther] = useState(false)

  // Edit Bill Modal State
  const [editingBill, setEditingBill] = useState<FinanceBill | null>(null)
  const [editBillAmountInput, setEditBillAmountInput] = useState('')
  const [editBillPrePctInput, setEditBillPrePctInput] = useState('0')
  const [editBillRefPctInput, setEditBillRefPctInput] = useState('0')
  const [editBillNoteInput, setEditBillNoteInput] = useState('')
  const [savingEditBill, setSavingEditBill] = useState(false)

  // Daily Capital & Held Capital Form
  const [capitalInput, setCapitalInput] = useState('')
  const [heldCapitalInput, setHeldCapitalInput] = useState('')
  const [heldNoteInput, setHeldNoteInput] = useState('')
  const [savingLedger, setSavingLedger] = useState(false)

  // Bill Creation State
  const [selectedChannelId, setSelectedChannelId] = useState<number | null>(null)
  const [selectedStoreId, setSelectedStoreId] = useState<number | null>(null)
  const [billAmountInput, setBillAmountInput] = useState('')
  const [prePercentInput, setPrePercentInput] = useState('5')
  const [refundPercentInput, setRefundPercentInput] = useState('0')
  const [billNote, setBillNote] = useState('')
  const [creatingBill, setCreatingBill] = useState(false)

  // Channel Modal State
  const [showChannelModal, setShowChannelModal] = useState(false)
  const [editingChannel, setEditingChannel] = useState<FinanceChannel | null>(null)
  const [chName, setChName] = useState('')
  const [chColor, setChColor] = useState('#0d9488')
  const [chImageUrl, setChImageUrl] = useState<string>('')
  const [chTwoTier, setChTwoTier] = useState(false)
  const [chPresetsStr, setChPresetsStr] = useState('1, 2, 3, 5')
  const [chRefundPresetsStr, setChRefundPresetsStr] = useState('0.8, 0.83, 0.9')

  // Store Modal State
  const [showStoreModal, setShowStoreModal] = useState(false)
  const [editingStore, setEditingStore] = useState<FinanceStore | null>(null)
  const [stChannelId, setStChannelId] = useState<number>(0)
  const [stName, setStName] = useState('')
  const [stDesc, setStDesc] = useState('')
  const [stImageUrl, setStImageUrl] = useState('')
  const [stPreDef, setStPreDef] = useState('0')
  const [stRefDef, setStRefDef] = useState('0')

  const loadData = async (date = selectedDate, month = selectedMonth) => {
    setLoading(true)
    try {
      const data = await financeApi.getOverview(date, month)
      setOverview(data)
      setCapitalInput(data.ledger.capital ? data.ledger.capital.toLocaleString('vi-VN') : '')
      setHeldCapitalInput(data.ledger.heldCapital ? data.ledger.heldCapital.toLocaleString('vi-VN') : '')
      setHeldNoteInput(data.ledger.heldNote || '')

      if (data.channels.length > 0) {
        const curCh = data.channels.find((c) => c.id === selectedChannelId) || data.channels[0]
        setSelectedChannelId(curCh.id)
        if (curCh.stores.length > 0) {
          const curSt = curCh.stores.find((s) => s.id === selectedStoreId) || curCh.stores[0]
          setSelectedStoreId(curSt.id)
          setPrePercentInput(String(curSt.defaultPreDiscountPercent || curCh.discountPresets[0] || 0))
          setRefundPercentInput(String(curSt.defaultRefundDiscountPercent || (curCh.isTwoTierDiscount ? curCh.refundPresets[0] || 0 : 0)))
        } else {
          setSelectedStoreId(null)
        }
      }
    } catch (err: any) {
      console.error('Load finance error:', err)
    } finally {
      setLoading(false)
    }
  }

  useEffect(() => {
    if (user?.role === 'admin') {
      loadData(selectedDate, selectedMonth)
    }
  }, [user?.role, selectedDate, selectedMonth])

  const activeChannel = useMemo(
    () => overview?.channels.find((c) => c.id === selectedChannelId) || null,
    [overview, selectedChannelId]
  )

  const handleSelectChannel = (ch: FinanceChannel) => {
    setSelectedChannelId(ch.id)
    if (ch.stores.length > 0) {
      const st = ch.stores[0]
      setSelectedStoreId(st.id)
      setPrePercentInput(String(st.defaultPreDiscountPercent || ch.discountPresets[0] || 0))
      setRefundPercentInput(String(ch.isTwoTierDiscount ? st.defaultRefundDiscountPercent || ch.refundPresets[0] || 0 : 0))
    } else {
      setSelectedStoreId(null)
      setPrePercentInput(String(ch.discountPresets[0] || 0))
      setRefundPercentInput(String(ch.isTwoTierDiscount ? ch.refundPresets[0] || 0 : 0))
    }
  }

  const handleSelectStore = (st: FinanceStore) => {
    setSelectedStoreId(st.id)
    if (st.defaultPreDiscountPercent > 0) {
      setPrePercentInput(String(st.defaultPreDiscountPercent))
    }
    if (activeChannel?.isTwoTierDiscount && st.defaultRefundDiscountPercent > 0) {
      setRefundPercentInput(String(st.defaultRefundDiscountPercent))
    }
  }

  const handleSaveLedger = async () => {
    setSavingLedger(true)
    try {
      await financeApi.updateLedger({
        date: selectedDate,
        capital: parseDigits(capitalInput),
        heldCapital: parseDigits(heldCapitalInput),
        heldNote: heldNoteInput.trim(),
      })
      await loadData()
    } catch (err: any) {
      alert('Lỗi lưu vốn ngày: ' + err.message)
    } finally {
      setSavingLedger(false)
    }
  }

  const billAmountNum = parseDigits(billAmountInput)
  const prePct = parseFloat(prePercentInput.replace(',', '.')) || 0
  const refundPct = activeChannel?.isTwoTierDiscount ? parseFloat(refundPercentInput.replace(',', '.')) || 0 : 0
  const previewPreDiscount = Math.round((billAmountNum * prePct) / 100)
  const previewRefundDiscount = Math.round((billAmountNum * refundPct) / 100)
  const previewTotalDiscount = previewPreDiscount + previewRefundDiscount

  const handleCreateBill = async (e: React.FormEvent) => {
    e.preventDefault()
    if (!selectedChannelId) return alert('Vui lòng chọn sản phẩm/kênh chi!')
    if (billAmountNum <= 0) return alert('Vui lòng nhập số tiền chi hợp lệ!')

    setCreatingBill(true)
    try {
      await financeApi.createBill({
        date: selectedDate,
        channelId: selectedChannelId,
        storeId: selectedStoreId,
        amount: billAmountNum,
        preDiscountPercent: prePct,
        refundDiscountPercent: refundPct,
        note: billNote.trim(),
      })
      setBillAmountInput('')
      setBillNote('')
      await loadData()
    } catch (err: any) {
      alert('Lỗi tạo bill: ' + err.message)
    } finally {
      setCreatingBill(false)
    }
  }

  const handleRecoverBill = async (
    billId: number,
    undo: boolean,
    recoveredAmount?: number,
    addToExisting = false
  ) => {
    try {
      await financeApi.recoverBill(billId, undo, recoveredAmount, addToExisting)
      await loadData()
    } catch (err: any) {
      alert('Lỗi cập nhật lấy lại vốn: ' + err.message)
    }
  }

  const openRecoverModal = (bill: FinanceBill) => {
    const remaining = Math.max(0, bill.amount - bill.recoveredAmount)
    setRecoverBillTarget(bill)
    setRecoverAmountInput(remaining > 0 ? remaining.toLocaleString('vi-VN') : '')
  }

  const handleConfirmPartialRecover = async (e: React.FormEvent) => {
    e.preventDefault()
    if (!recoverBillTarget) return
    const amt = parseDigits(recoverAmountInput)
    if (amt <= 0) return alert('Vui lòng nhập số tiền thu hồi hợp lệ!')
    setRecoverSubmitting(true)
    try {
      await financeApi.recoverBill(recoverBillTarget.id, false, amt, true)
      setRecoverBillTarget(null)
      await loadData()
    } catch (err: any) {
      alert('Lỗi thu hồi vốn: ' + err.message)
    } finally {
      setRecoverSubmitting(false)
    }
  }

  const handleToggleDiscountCollected = async (bill: FinanceBill) => {
    try {
      await financeApi.collectDiscount(bill.id, !bill.isDiscountCollected, bill.discountNote || undefined)
      await loadData()
    } catch (err: any) {
      alert('Lỗi cập nhật trạng thái giảm giá: ' + err.message)
    }
  }

  const openDiscountNoteModal = (bill: FinanceBill) => {
    setDiscountNoteTarget(bill)
    setDiscountNoteInput(bill.discountNote || '')
  }

  const handleSaveDiscountNote = async (e: React.FormEvent) => {
    e.preventDefault()
    if (!discountNoteTarget) return
    setDiscountNoteSaving(true)
    try {
      await financeApi.collectDiscount(
        discountNoteTarget.id,
        discountNoteTarget.isDiscountCollected,
        discountNoteInput.trim()
      )
      setDiscountNoteTarget(null)
      await loadData()
    } catch (err: any) {
      alert('Lỗi lưu ghi chú giảm giá: ' + err.message)
    } finally {
      setDiscountNoteSaving(false)
    }
  }

  const handleCreateOtherExpense = async (e: React.FormEvent) => {
    e.preventDefault()
    const amt = parseDigits(otherAmountInput)
    if (amt <= 0) return alert('Vui lòng nhập số tiền chi phí khác hợp lệ!')
    setCreatingOther(true)
    try {
      await financeApi.createOtherExpense({
        date: selectedDate,
        amount: amt,
        note: otherNoteInput.trim() || 'Chi phí khác',
      })
      setOtherAmountInput('')
      setOtherNoteInput('')
      await loadData()
    } catch (err: any) {
      alert('Lỗi thêm chi phí khác: ' + err.message)
    } finally {
      setCreatingOther(false)
    }
  }

  const handleToggleOtherReturn = async (id: number) => {
    try {
      await financeApi.toggleOtherExpenseReturn(id)
      await loadData()
    } catch (err: any) {
      alert('Lỗi cập nhật trạng thái hoàn lại: ' + err.message)
    }
  }

  const handleDeleteOtherExpense = async (id: number) => {
    if (!confirm('Xóa khoản chi phí khác này? Vốn sẽ được tính lại.')) return
    try {
      await financeApi.deleteOtherExpense(id)
      await loadData()
    } catch (err: any) {
      alert('Lỗi xóa chi phí khác: ' + err.message)
    }
  }

  const openEditBillModal = (bill: FinanceBill) => {
    setEditingBill(bill)
    setEditBillAmountInput(bill.amount > 0 ? bill.amount.toLocaleString('vi-VN') : '')
    setEditBillPrePctInput(String(bill.preDiscountPercent || 0))
    setEditBillRefPctInput(String(bill.refundDiscountPercent || 0))
    setEditBillNoteInput(bill.note || '')
  }

  const handleSaveEditBill = async (e: React.FormEvent) => {
    e.preventDefault()
    if (!editingBill) return
    const amt = parseDigits(editBillAmountInput)
    if (amt <= 0) return alert('Vui lòng nhập số tiền hợp lệ!')
    const prePctVal = parseFloat(editBillPrePctInput.replace(',', '.')) || 0
    const ch = overview?.channels.find((c) => c.id === editingBill.channelId)
    const refPctVal = ch?.isTwoTierDiscount ? parseFloat(editBillRefPctInput.replace(',', '.')) || 0 : 0

    setSavingEditBill(true)
    try {
      await financeApi.updateBill(editingBill.id, {
        amount: amt,
        preDiscountPercent: prePctVal,
        refundDiscountPercent: refPctVal,
        note: editBillNoteInput.trim(),
      })
      setEditingBill(null)
      await loadData()
    } catch (err: any) {
      alert('Lỗi cập nhật bill: ' + err.message)
    } finally {
      setSavingEditBill(false)
    }
  }

  const handleDeleteBill = async (billId: number) => {
    if (!confirm('Xóa bill này? Vốn sẽ được tính lại tự động.')) return
    try {
      await financeApi.deleteBill(billId)
      await loadData()
    } catch (err: any) {
      alert('Lỗi xóa bill: ' + err.message)
    }
  }

  const handleUploadImageFor = async (
    e: React.ChangeEvent<HTMLInputElement>,
    setter: (url: string) => void
  ) => {
    const file = e.target.files?.[0]
    if (!file) return
    try {
      const { dataUrl } = await compressImage(file, 400, 0.75)
      if (dataUrl) setter(dataUrl)
    } catch {
      alert('Không thể nén ảnh!')
    }
  }

  const openChannelModal = (ch?: FinanceChannel) => {
    if (ch) {
      setEditingChannel(ch)
      setChName(ch.name)
      setChColor(ch.color)
      setChImageUrl(ch.imageUrl || '')
      setChTwoTier(ch.isTwoTierDiscount)
      setChPresetsStr((ch.discountPresets || []).join(', '))
      setChRefundPresetsStr((ch.refundPresets || []).join(', '))
    } else {
      setEditingChannel(null)
      setChName('')
      setChColor('#0d9488')
      setChImageUrl('')
      setChTwoTier(false)
      setChPresetsStr('1, 2, 3, 5')
      setChRefundPresetsStr('0.8, 0.83, 0.9')
    }
    setShowChannelModal(true)
  }

  const handleSaveChannel = async (e: React.FormEvent) => {
    e.preventDefault()
    if (!chName.trim()) return
    const parseList = (s: string) =>
      s
        .split(/[,;]+/)
        .map((x) => parseFloat(x.trim().replace(',', '.')))
        .filter((n) => !isNaN(n) && n >= 0)

    const payload = {
      name: chName.trim(),
      color: chColor,
      imageUrl: chImageUrl || null,
      isTwoTierDiscount: chTwoTier,
      discountPresets: parseList(chPresetsStr),
      refundPresets: parseList(chRefundPresetsStr),
    }

    try {
      if (editingChannel) {
        await financeApi.updateChannel(editingChannel.id, payload)
      } else {
        await financeApi.createChannel(payload)
      }
      setShowChannelModal(false)
      await loadData()
    } catch (err: any) {
      alert('Lỗi lưu danh mục: ' + err.message)
    }
  }

  const openStoreModal = (channelId: number, st?: FinanceStore) => {
    setStChannelId(channelId)
    if (st) {
      setEditingStore(st)
      setStName(st.name)
      setStDesc(st.description || '')
      setStImageUrl(st.imageUrl || '')
      setStPreDef(String(st.defaultPreDiscountPercent || 0))
      setStRefDef(String(st.defaultRefundDiscountPercent || 0))
    } else {
      setEditingStore(null)
      setStName('')
      setStDesc('')
      setStImageUrl('')
      setStPreDef('0')
      setStRefDef('0')
    }
    setShowStoreModal(true)
  }

  const handleSaveStore = async (e: React.FormEvent) => {
    e.preventDefault()
    if (!stName.trim()) return
    const payload = {
      channelId: stChannelId,
      name: stName.trim(),
      description: stDesc.trim(),
      imageUrl: stImageUrl || null,
      defaultPreDiscountPercent: parseFloat(stPreDef.replace(',', '.')) || 0,
      defaultRefundDiscountPercent: parseFloat(stRefDef.replace(',', '.')) || 0,
    }
    try {
      if (editingStore) {
        await financeApi.updateStore(editingStore.id, payload)
      } else {
        await financeApi.createStore(payload)
      }
      setShowStoreModal(false)
      await loadData()
    } catch (err: any) {
      alert('Lỗi lưu cửa hàng: ' + err.message)
    }
  }

  const handleAdminLogin = async (e: React.FormEvent) => {
    e.preventDefault()
    setLoginErr('')
    if (!username.trim() || !password.trim()) {
      setLoginErr('Vui lòng nhập tài khoản và mật khẩu quản trị.')
      return
    }
    setIsLoggingIn(true)
    try {
      const u = username.trim()
      await login({
        email: u.toLowerCase() === 'admin' ? 'admin@nhaxuong.vn' : u,
        password: password.trim(),
      })
    } catch (err: any) {
      setLoginErr(err?.message || 'Sai tài khoản hoặc mật khẩu!')
    } finally {
      setIsLoggingIn(false)
    }
  }

  // Gate if not Admin
  if (!user || user.role !== 'admin') {
    return (
      <div className="min-h-screen bg-slate-950 flex flex-col items-center justify-center p-4 antialiased">
        <div className="w-full max-w-md rounded-3xl border border-slate-800 bg-slate-900/95 p-6 sm:p-8 shadow-2xl">
          <div className="text-center mb-6">
            <div className="inline-flex h-14 w-14 items-center justify-center rounded-2xl bg-gradient-to-br from-emerald-500 to-teal-700 text-white shadow-lg mb-3">
              <Wallet className="h-7 w-7" />
            </div>
            <h1 className="text-xl font-black text-white">SỔ THU CHI & VỐN (/admin02)</h1>
            <p className="text-xs text-slate-400 mt-1">Đăng nhập tài khoản Quản Trị Viên để truy cập</p>
          </div>
          {loginErr && (
            <div className="mb-4 flex items-center gap-2 rounded-xl bg-red-950/60 p-3 text-xs text-red-300 border border-red-800">
              <AlertCircle className="w-4 h-4 shrink-0" />
              <span>{loginErr}</span>
            </div>
          )}
          <form onSubmit={handleAdminLogin} className="space-y-3">
            <input
              type="text"
              placeholder="Tài khoản admin..."
              value={username}
              onChange={(e) => setUsername(e.target.value)}
              className="w-full rounded-xl border border-slate-700 bg-slate-800 p-3 text-xs text-white font-bold"
            />
            <div className="relative">
              <Lock className="absolute left-3 top-3.5 h-4 w-4 text-slate-400" />
              <input
                type="password"
                placeholder="Mật khẩu quản trị..."
                value={password}
                onChange={(e) => setPassword(e.target.value)}
                className="w-full rounded-xl border border-slate-700 bg-slate-800 py-3 pl-9 pr-3 text-xs text-white font-bold"
              />
            </div>
            <button
              type="submit"
              disabled={isLoggingIn || authLoading}
              className="w-full flex items-center justify-center gap-2 rounded-xl bg-emerald-600 hover:bg-emerald-500 py-3 text-xs font-bold text-white transition cursor-pointer"
            >
              <KeyRound className="w-4 h-4" />
              <span>ĐĂNG NHẬP QUẢN LÝ THU CHI</span>
              <ArrowRight className="w-4 h-4" />
            </button>
          </form>
        </div>
      </div>
    )
  }

  const ledger = overview?.ledger

  return (
    <div className="min-h-screen bg-slate-950 text-slate-100 pb-16 antialiased">
      {/* Header */}
      <header className="sticky top-0 z-40 bg-slate-900/95 backdrop-blur-md border-b border-slate-800 px-3 sm:px-6 py-3">
        <div className="max-w-7xl mx-auto flex flex-wrap items-center justify-between gap-2">
          <div className="flex items-center gap-2.5">
            <div className="h-9 w-9 rounded-xl bg-gradient-to-br from-emerald-500 to-teal-700 flex items-center justify-center text-white shadow">
              <Wallet className="w-5 h-5" />
            </div>
            <div>
              <h1 className="text-sm sm:text-base font-black text-white flex items-center gap-2">
                <span>QUẢN LÝ THU CHI & VỐN</span>
                <span className="text-[10px] px-2 py-0.5 rounded-full bg-emerald-500/20 text-emerald-300 border border-emerald-500/30">
                  /admin02
                </span>
              </h1>
              <p className="text-[10.5px] text-slate-400">MoMo • VNPay • Shopee • POS • Vốn Ngâm & Thu Hồi</p>
            </div>
          </div>

          <div className="flex flex-wrap items-center gap-2">
            <div className="flex items-center gap-1.5 bg-slate-800 border border-slate-700 rounded-xl px-2.5 py-1.5" title="Lọc theo ngày">
              <Calendar className="w-3.5 h-3.5 text-teal-400" />
              <input
                type="date"
                value={selectedDate}
                onChange={(e) => {
                  setSelectedDate(e.target.value)
                  setSelectedMonth(e.target.value.slice(0, 7))
                }}
                className="bg-transparent text-xs font-bold text-white focus:outline-none"
              />
            </div>

            <div className="flex items-center gap-1.5 bg-slate-800 border border-slate-700 rounded-xl px-2.5 py-1.5" title="Lọc tổng hợp theo tháng">
              <span className="text-[10px] font-bold text-amber-300">Tháng:</span>
              <input
                type="month"
                value={selectedMonth}
                onChange={(e) => setSelectedMonth(e.target.value)}
                className="bg-transparent text-xs font-bold text-white focus:outline-none"
              />
            </div>

            <button
              onClick={() => logout()}
              className="p-2 rounded-xl border border-red-900/60 bg-red-950/30 text-red-400 hover:bg-red-900/50 text-xs cursor-pointer"
              title="Đăng xuất"
            >
              <LogOut className="w-4 h-4" />
            </button>
          </div>
        </div>

        {/* Sub-Tabs */}
        <div className="max-w-7xl mx-auto flex items-center gap-1.5 mt-3 overflow-x-auto text-xs font-bold">
          <button
            onClick={() => setActiveTab('ledger')}
            className={cn(
              'px-3.5 py-2 rounded-xl flex items-center gap-1.5 whitespace-nowrap cursor-pointer transition',
              activeTab === 'ledger' ? 'bg-emerald-600 text-white' : 'bg-slate-800/80 text-slate-300 hover:bg-slate-800'
            )}
          >
            <Wallet className="w-3.5 h-3.5" />
            <span>Sổ Chi & Tạo Bill Ngày</span>
          </button>
          <button
            onClick={() => setActiveTab('history')}
            className={cn(
              'px-3.5 py-2 rounded-xl flex items-center gap-1.5 whitespace-nowrap cursor-pointer transition',
              activeTab === 'history' ? 'bg-emerald-600 text-white' : 'bg-slate-800/80 text-slate-300 hover:bg-slate-800'
            )}
          >
            <History className="w-3.5 h-3.5" />
            <span>Lịch Sử Các Ngày Trước ({overview?.history.length || 0})</span>
          </button>
          <button
            onClick={() => setActiveTab('catalog')}
            className={cn(
              'px-3.5 py-2 rounded-xl flex items-center gap-1.5 whitespace-nowrap cursor-pointer transition',
              activeTab === 'catalog' ? 'bg-emerald-600 text-white' : 'bg-slate-800/80 text-slate-300 hover:bg-slate-800'
            )}
          >
            <Settings className="w-3.5 h-3.5" />
            <span>Sản Phẩm Chi & Cửa Hàng</span>
          </button>
        </div>
      </header>

      <main className="max-w-7xl mx-auto px-3 sm:px-6 pt-5 space-y-5">
        {loading && !overview && (
          <div className="text-center py-12 text-xs text-slate-400">Đang tải dữ liệu sổ thu chi...</div>
        )}

        {/* TAB 1: DAILY LEDGER & CREATE BILL */}
        {activeTab === 'ledger' && (
          <>
            {/* Top History Quick Strip */}
            {overview && overview.history.length > 0 && (
              <div className="flex items-center gap-2 overflow-x-auto pb-1">
                <span className="text-[11px] font-bold text-slate-400 shrink-0 flex items-center gap-1">
                  <History className="w-3.5 h-3.5 text-teal-400" />
                  Ngày trước:
                </span>
                {overview.history.slice(0, 10).map((h) => (
                  <button
                    key={h.date}
                    onClick={() => {
                      setSelectedDate(h.date)
                      setSelectedMonth(h.date.slice(0, 7))
                    }}
                    className={cn(
                      'px-2.5 py-1 rounded-lg text-[11px] font-bold border shrink-0 cursor-pointer transition',
                      h.date === selectedDate
                        ? 'bg-teal-600 border-teal-400 text-white'
                        : 'bg-slate-900 border-slate-800 text-slate-300 hover:border-slate-600'
                    )}
                  >
                    {h.date.slice(5)} ({h.billCount} bill)
                  </button>
                ))}
              </div>
            )}

            {/* VỐN & VỐN NGÂM + SUMMARY CARDS */}
            <div className="grid grid-cols-1 lg:grid-cols-12 gap-4">
              {/* Vốn ngày + Vốn ngâm Editor */}
              <div className="lg:col-span-6 rounded-2xl border border-slate-800 bg-slate-900/90 p-4 space-y-3">
                <div className="flex items-center justify-between">
                  <h2 className="text-xs font-black uppercase text-emerald-400">
                    Vốn Ngày {selectedDate} (Tự nối từ ngày trước)
                  </h2>
                  <button
                    type="button"
                    onClick={handleSaveLedger}
                    disabled={savingLedger}
                    className="px-3 py-1.5 rounded-xl bg-emerald-600 hover:bg-emerald-500 text-white text-xs font-bold cursor-pointer disabled:opacity-50"
                  >
                    {savingLedger ? 'Đang lưu...' : 'Lưu Vốn & Vốn Ngâm'}
                  </button>
                </div>

                <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
                  {/* Vốn đầu ngày */}
                  <div>
                    <label className="block text-[11px] font-semibold text-slate-400 mb-1">
                      Vốn ngày (VD: 135.000.000)
                    </label>
                    <div className="flex gap-1.5">
                      <input
                        type="text"
                        inputMode="numeric"
                        value={capitalInput}
                        onChange={(e) => {
                          const n = parseDigits(e.target.value)
                          setCapitalInput(n > 0 ? n.toLocaleString('vi-VN') : '')
                        }}
                        placeholder="135.000.000"
                        className="w-full rounded-xl border border-slate-700 bg-slate-950 px-3 py-2 text-sm font-black text-emerald-300"
                      />
                      <button
                        type="button"
                        onClick={() => {
                          const n = parseDigits(capitalInput) * 1000
                          if (n > 0) setCapitalInput(n.toLocaleString('vi-VN'))
                        }}
                        className="px-2.5 rounded-xl bg-slate-800 border border-slate-700 text-xs font-black text-teal-300 hover:bg-slate-700 cursor-pointer shrink-0"
                        title="Thêm .000 nhanh"
                      >
                        .000
                      </button>
                    </div>
                  </div>

                  {/* Vốn ngâm */}
                  <div>
                    <label className="block text-[11px] font-semibold text-slate-400 mb-1">
                      Vốn ngâm (VD: 40.000.000)
                    </label>
                    <div className="flex gap-1.5">
                      <input
                        type="text"
                        inputMode="numeric"
                        value={heldCapitalInput}
                        onChange={(e) => {
                          const n = parseDigits(e.target.value)
                          setHeldCapitalInput(n > 0 ? n.toLocaleString('vi-VN') : '')
                        }}
                        placeholder="40.000.000"
                        className="w-full rounded-xl border border-slate-700 bg-slate-950 px-3 py-2 text-sm font-black text-amber-300"
                      />
                      <button
                        type="button"
                        onClick={() => {
                          const n = parseDigits(heldCapitalInput) * 1000
                          if (n > 0) setHeldCapitalInput(n.toLocaleString('vi-VN'))
                        }}
                        className="px-2.5 rounded-xl bg-slate-800 border border-slate-700 text-xs font-black text-amber-300 hover:bg-slate-700 cursor-pointer shrink-0"
                      >
                        .000
                      </button>
                    </div>
                  </div>
                </div>

                <div>
                  <input
                    type="text"
                    value={heldNoteInput}
                    onChange={(e) => setHeldNoteInput(e.target.value)}
                    placeholder="Ghi chú vốn ngâm ở đâu (VD: Đang ngâm ở MoMo / VNPay / POS...)"
                    className="w-full rounded-xl border border-slate-700 bg-slate-950 px-3 py-2 text-xs text-slate-200"
                  />
                </div>
              </div>

              {/* Summary Boxes: Đã chi / Lấy lại vốn + Giảm giá đã lấy + Giảm giá chưa lấy */}
              <div className="lg:col-span-6 grid grid-cols-1 sm:grid-cols-2 gap-3">
                {/* Đã chi / Đã lấy lại vốn + Âm vốn */}
                <div className="rounded-2xl border border-slate-800 bg-slate-900/90 p-4 flex flex-col justify-between">
                  <div>
                    <div className="text-[11px] font-bold text-slate-400 uppercase flex items-center gap-1.5">
                      <TrendingDown className="w-3.5 h-3.5 text-rose-400" />
                      <span>Đã Chi / Đã Lấy Lại Vốn</span>
                    </div>
                    <div className="text-base sm:text-lg font-black text-white mt-1.5">
                      {(ledger?.totalSpent || 0).toLocaleString('vi-VN')}
                      <span className="text-slate-400 mx-1">/</span>
                      <span className="text-emerald-400">
                        {(ledger?.totalRecovered || 0).toLocaleString('vi-VN')}
                      </span>
                    </div>
                  </div>

                  <div className="mt-2 pt-2 border-t border-slate-800 text-xs">
                    {(ledger?.negativeCapital || 0) > 0 ? (
                      <div className="text-rose-400 font-bold">
                        ⚠️ Đang âm vốn: {fmtVnd(ledger?.negativeCapital)}{' '}
                        <span className="text-[10px] text-slate-400 font-normal">
                          ({(ledger?.totalSpent || 0).toLocaleString('vi-VN')} -{' '}
                          {(ledger?.totalRecovered || 0).toLocaleString('vi-VN')})
                        </span>
                      </div>
                    ) : (
                      <div className="text-emerald-400 font-bold">
                        ✅ Đã thu hồi đủ vốn ({fmtVnd(Math.abs(ledger?.negativeCapital || 0))})
                      </div>
                    )}
                    <div className="text-[11px] text-teal-300 font-semibold mt-1">
                      Vốn còn lại hôm nay: {fmtVnd(ledger?.remainingCapital)}
                    </div>
                    {(ledger?.totalOtherExpense || 0) > 0 && (
                      <div className="text-[10.5px] text-purple-300 font-semibold mt-0.5">
                        Đã trừ chi phí khác: -{fmtVnd(ledger?.totalOtherExpense)}
                      </div>
                    )}
                  </div>
                </div>

                {/* Tiền giảm giá ĐÃ LẤY ĐƯỢC lọc theo ngày hoặc theo tháng */}
                <div className="rounded-2xl border border-slate-800 bg-slate-900/90 p-4 flex flex-col justify-between">
                  <div>
                    <div className="flex items-center justify-between gap-2">
                      <div className="text-[11px] font-bold text-slate-400 uppercase flex items-center gap-1.5">
                        <BadgePercent className="w-3.5 h-3.5 text-amber-400" />
                        <span>
                          Giảm Giá Đã Lấy {discountFilterMode === 'day' ? `(${selectedDate.slice(5)})` : `(T${selectedMonth.slice(5)})`}
                        </span>
                      </div>
                      <div className="flex bg-slate-950 p-0.5 rounded-lg border border-slate-800 text-[10px] font-bold">
                        <button
                          type="button"
                          onClick={() => setDiscountFilterMode('day')}
                          className={cn(
                            'px-2 py-0.5 rounded-md cursor-pointer',
                            discountFilterMode === 'day' ? 'bg-amber-500 text-slate-950' : 'text-slate-400'
                          )}
                        >
                          Ngày
                        </button>
                        <button
                          type="button"
                          onClick={() => setDiscountFilterMode('month')}
                          className={cn(
                            'px-2 py-0.5 rounded-md cursor-pointer',
                            discountFilterMode === 'month' ? 'bg-amber-500 text-slate-950' : 'text-slate-400'
                          )}
                        >
                          Tháng
                        </button>
                      </div>
                    </div>
                    <div className="text-lg sm:text-xl font-black text-amber-400 mt-1.5">
                      {fmtVnd(discountFilterMode === 'day' ? ledger?.totalDiscount : overview?.monthTotalDiscount)}
                    </div>
                  </div>

                  <div className="mt-2 pt-2 border-t border-slate-800 text-[11px] space-y-0.5 text-slate-300">
                    <div className="flex justify-between">
                      <span className="text-rose-400 font-semibold">Chi trước (VNPay + POS):</span>
                      <b className="text-rose-400">
                        {fmtVnd(discountFilterMode === 'day' ? ledger?.totalPreDiscount : overview?.monthTotalPreDiscount)}
                      </b>
                    </div>
                    <div className="flex justify-between">
                      <span>Vốn hoàn lại (VNPay + POS):</span>
                      <b className="text-teal-300">
                        {fmtVnd(
                          discountFilterMode === 'day'
                            ? ledger?.totalTwoTierRefundDiscount
                            : overview?.monthTotalTwoTierRefundDiscount
                        )}
                      </b>
                    </div>
                    <div className="flex justify-between">
                      <span>Hoàn lại (MoMo):</span>
                      <b className="text-emerald-300">
                        {fmtVnd(discountFilterMode === 'day' ? ledger?.totalRefundDiscount : overview?.monthTotalRefundDiscount)}
                      </b>
                    </div>
                    <div className="flex justify-between text-[10.5px] text-slate-400">
                      <span>Số bill ({discountFilterMode === 'day' ? 'ngày' : 'tháng'}):</span>
                      <b className="text-slate-200">
                        {discountFilterMode === 'day' ? ledger?.billCount || 0 : overview?.monthBillCount || 0} bill
                      </b>
                    </div>
                  </div>
                </div>

                {/* Ô LỌC RIÊNG: GIẢM GIÁ CHƯA LẤY ĐƯỢC */}
                <div className="sm:col-span-2 rounded-2xl border border-orange-500/40 bg-orange-950/20 p-3.5 flex flex-wrap items-center justify-between gap-3">
                  <div>
                    <div className="text-[11px] font-black uppercase text-orange-300 flex items-center gap-1.5">
                      <AlertCircle className="w-3.5 h-3.5 text-orange-400" />
                      <span>
                        Giảm Giá Chưa Lấy Được ({discountFilterMode === 'day' ? `Ngày ${selectedDate.slice(5)}` : `Tháng ${selectedMonth}`})
                      </span>
                    </div>
                    <div className="flex items-baseline gap-2.5 mt-1">
                      <span className="text-lg font-black text-orange-400">
                        {fmtVnd(
                          discountFilterMode === 'day'
                            ? ledger?.totalPendingDiscount
                            : overview?.monthTotalPendingDiscount
                        )}
                      </span>
                      <span className="text-[11px] text-slate-300 font-semibold">
                        ({discountFilterMode === 'day'
                          ? ledger?.pendingDiscountBillCount || 0
                          : overview?.monthPendingDiscountBillCount || 0}{' '}
                        bill chưa lấy)
                      </span>
                    </div>
                  </div>

                  <button
                    type="button"
                    onClick={() =>
                      setBillListFilter((prev) => (prev === 'pending_discount' ? 'day' : 'pending_discount'))
                    }
                    className={cn(
                      'px-3.5 py-2 rounded-xl text-xs font-black border cursor-pointer transition',
                      billListFilter === 'pending_discount'
                        ? 'bg-orange-500 text-slate-950 border-orange-400'
                        : 'bg-slate-900 text-orange-300 border-orange-500/40 hover:bg-orange-950/50'
                    )}
                  >
                    {billListFilter === 'pending_discount'
                      ? 'Đang lọc: Chưa lấy giảm giá (Bấm để xem tất cả)'
                      : `Lọc Xem ${overview?.monthPendingDiscountBillCount || 0} Bill Chưa Lấy Giảm Giá`}
                  </button>
                </div>
              </div>
            </div>

            {/* CREATE BILL + PIE CHART */}
            <div className="grid grid-cols-1 lg:grid-cols-12 gap-4">
              {/* Left: Tạo Bill Cửa Hàng */}
              <form
                onSubmit={handleCreateBill}
                className="lg:col-span-7 rounded-2xl border border-slate-800 bg-slate-900/90 p-4 space-y-4"
              >
                <div className="flex items-center justify-between">
                  <h2 className="text-xs sm:text-sm font-black uppercase text-white flex items-center gap-2">
                    <Plus className="w-4 h-4 text-emerald-400" />
                    <span>Tạo Bill Chi Tiêu Cửa Hàng</span>
                  </h2>
                  <button
                    type="button"
                    onClick={() => setActiveTab('catalog')}
                    className="text-[11px] text-teal-400 hover:underline font-bold cursor-pointer"
                  >
                    + Cấu hình Sản phẩm & Cửa hàng
                  </button>
                </div>

                {/* Bước 1: Chọn ô ảnh sản phẩm chi */}
                <div>
                  <label className="block text-[11px] font-bold text-slate-400 mb-2">
                    1. Chọn sản phẩm / kênh chi:
                  </label>
                  <div className="grid grid-cols-3 sm:grid-cols-5 gap-2">
                    {overview?.channels.map((ch) => (
                      <button
                        key={ch.id}
                        type="button"
                        onClick={() => handleSelectChannel(ch)}
                        className={cn(
                          'p-2 rounded-xl border text-center transition cursor-pointer flex flex-col items-center gap-1.5',
                          selectedChannelId === ch.id
                            ? 'bg-slate-800 border-emerald-400 ring-2 ring-emerald-500/40'
                            : 'bg-slate-950 border-slate-800 hover:border-slate-600'
                        )}
                      >
                        {ch.imageUrl ? (
                          <img src={ch.imageUrl} alt={ch.name} className="w-9 h-9 rounded-lg object-cover" />
                        ) : (
                          <div
                            className="w-9 h-9 rounded-lg flex items-center justify-center text-white font-black text-xs"
                            style={{ backgroundColor: ch.color }}
                          >
                            {ch.name.slice(0, 3).toUpperCase()}
                          </div>
                        )}
                        <span className="text-[11px] font-bold text-white truncate w-full">{ch.name}</span>
                      </button>
                    ))}
                  </div>
                </div>

                {/* Bước 2: Chọn cửa hàng nhỏ */}
                {activeChannel && (
                  <div>
                    <div className="flex items-center justify-between mb-2">
                      <label className="text-[11px] font-bold text-slate-400">
                        2. Chọn cửa hàng thuộc {activeChannel.name}:
                      </label>
                      <button
                        type="button"
                        onClick={() => openStoreModal(activeChannel.id)}
                        className="text-[11px] text-emerald-400 font-bold hover:underline cursor-pointer"
                      >
                        + Thêm cửa hàng
                      </button>
                    </div>

                    {activeChannel.stores.length === 0 ? (
                      <div className="p-3 rounded-xl bg-slate-950 border border-slate-800 text-xs text-slate-400">
                        Chưa có cửa hàng nào. Bạn có thể bấm "+ Thêm cửa hàng" hoặc nhập bill trực tiếp cho {activeChannel.name}.
                      </div>
                    ) : (
                      <div className="grid grid-cols-1 sm:grid-cols-3 gap-2">
                        {activeChannel.stores.map((st) => (
                          <button
                            key={st.id}
                            type="button"
                            onClick={() => handleSelectStore(st)}
                            className={cn(
                              'flex items-center gap-2.5 p-2 rounded-xl border text-left transition cursor-pointer',
                              selectedStoreId === st.id
                                ? 'bg-slate-800 border-teal-400 ring-1 ring-teal-400'
                                : 'bg-slate-950 border-slate-800 hover:border-slate-600'
                            )}
                          >
                            {st.imageUrl ? (
                              <img src={st.imageUrl} alt={st.name} className="w-10 h-10 rounded-lg object-cover shrink-0" />
                            ) : (
                              <div className="w-10 h-10 rounded-lg bg-slate-800 flex items-center justify-center shrink-0">
                                <Store className="w-5 h-5 text-teal-400" />
                              </div>
                            )}
                            <div className="min-w-0">
                              <div className="text-xs font-black text-white truncate">{st.name}</div>
                              <div className="text-[10px] text-slate-400 truncate">
                                {st.description || activeChannel.name}
                              </div>
                            </div>
                          </button>
                        ))}
                      </div>
                    )}
                  </div>
                )}

                {/* Bước 3: Nhập số tiền & % Giảm giá */}
                <div className="space-y-3 pt-1">
                  <div>
                    <label className="block text-[11px] font-bold text-slate-400 mb-1">
                      3. Nhập số tiền chi (VD: 5.000.000):
                    </label>
                    <div className="flex gap-1.5">
                      <input
                        type="text"
                        inputMode="numeric"
                        value={billAmountInput}
                        onChange={(e) => {
                          const n = parseDigits(e.target.value)
                          setBillAmountInput(n > 0 ? n.toLocaleString('vi-VN') : '')
                        }}
                        placeholder="5.000.000"
                        className="w-full rounded-xl border border-slate-700 bg-slate-950 px-3 py-2.5 text-base font-black text-white"
                      />
                      <button
                        type="button"
                        onClick={() => {
                          const n = parseDigits(billAmountInput) * 1000
                          if (n > 0) setBillAmountInput(n.toLocaleString('vi-VN'))
                        }}
                        className="px-3 rounded-xl bg-slate-800 border border-slate-700 text-xs font-black text-teal-300 hover:bg-slate-700 cursor-pointer shrink-0"
                      >
                        .000
                      </button>
                    </div>
                    <div className="flex flex-wrap gap-1.5 mt-1.5">
                      {[1000000, 3000000, 5000000, 10000000, 20000000, 50000000].map((v) => (
                        <button
                          key={v}
                          type="button"
                          onClick={() => setBillAmountInput(v.toLocaleString('vi-VN'))}
                          className="px-2 py-0.5 rounded-lg bg-slate-800 hover:bg-slate-700 text-[10.5px] font-bold text-slate-300 border border-slate-700 cursor-pointer"
                        >
                          {v.toLocaleString('vi-VN')}
                        </button>
                      ))}
                    </div>
                  </div>

                  {/* % Giảm giá (1 loại hoặc 2 loại cho POS) */}
                  <div className={cn('grid gap-3', activeChannel?.isTwoTierDiscount ? 'grid-cols-1 sm:grid-cols-2' : 'grid-cols-1')}>
                    <div>
                      <label className="block text-[11px] font-bold text-slate-400 mb-1">
                        {activeChannel?.isTwoTierDiscount
                          ? '% Giảm giá chi trước (VD: 1.35%):'
                          : '% Giảm giá (VD: 5%):'}
                      </label>
                      <input
                        type="text"
                        inputMode="decimal"
                        value={prePercentInput}
                        onChange={(e) => setPrePercentInput(e.target.value)}
                        className="w-full rounded-xl border border-slate-700 bg-slate-950 px-3 py-2 text-sm font-bold text-amber-300"
                      />
                      <div className="flex flex-wrap gap-1 mt-1.5">
                        {(activeChannel?.discountPresets || [1, 2, 3, 5]).map((p) => (
                          <button
                            key={p}
                            type="button"
                            onClick={() => setPrePercentInput(String(p))}
                            className="px-2 py-0.5 rounded-lg bg-amber-500/10 hover:bg-amber-500/20 text-[10.5px] font-bold text-amber-300 border border-amber-500/30 cursor-pointer"
                          >
                            {p}%
                          </button>
                        ))}
                      </div>
                    </div>

                    {activeChannel?.isTwoTierDiscount && (
                      <div>
                        <label className="block text-[11px] font-bold text-slate-400 mb-1">
                          % Giảm giá hoàn lại (VD: 0.83%):
                        </label>
                        <input
                          type="text"
                          inputMode="decimal"
                          value={refundPercentInput}
                          onChange={(e) => setRefundPercentInput(e.target.value)}
                          className="w-full rounded-xl border border-slate-700 bg-slate-950 px-3 py-2 text-sm font-bold text-emerald-300"
                        />
                        <div className="flex flex-wrap gap-1 mt-1.5">
                          {(activeChannel?.refundPresets || [0.8, 0.83, 0.9]).map((p) => (
                            <button
                              key={p}
                              type="button"
                              onClick={() => setRefundPercentInput(String(p))}
                              className="px-2 py-0.5 rounded-lg bg-emerald-500/10 hover:bg-emerald-500/20 text-[10.5px] font-bold text-emerald-300 border border-emerald-500/30 cursor-pointer"
                            >
                              {p}%
                            </button>
                          ))}
                        </div>
                      </div>
                    )}
                  </div>

                  {/* Preview tính toán trước khi tạo */}
                  {billAmountNum > 0 && (
                    <div className="rounded-xl bg-slate-950 border border-slate-800 p-3 text-xs space-y-1">
                      <div className="flex justify-between">
                        <span className="text-slate-400">
                          {activeChannel?.isTwoTierDiscount ? 'Giảm giá chi trước:' : 'Tiền giảm giá:'}
                        </span>
                        <b className="text-amber-300">{fmtVnd(previewPreDiscount)}</b>
                      </div>
                      {activeChannel?.isTwoTierDiscount && (
                        <div className="flex justify-between">
                          <span className="text-slate-400">Giảm giá hoàn lại:</span>
                          <b className="text-emerald-300">{fmtVnd(previewRefundDiscount)}</b>
                        </div>
                      )}
                      <div className="flex justify-between pt-1 border-t border-slate-800">
                        <span className="font-bold text-white">Tổng tiền giảm giá Bill này:</span>
                        <b className="text-amber-400">{fmtVnd(previewTotalDiscount)}</b>
                      </div>
                    </div>
                  )}

                  <input
                    type="text"
                    value={billNote}
                    onChange={(e) => setBillNote(e.target.value)}
                    placeholder="Ghi chú bill (tùy chọn)..."
                    className="w-full rounded-xl border border-slate-700 bg-slate-950 px-3 py-2 text-xs text-slate-200"
                  />

                  <button
                    type="submit"
                    disabled={creatingBill}
                    className="w-full py-3 rounded-xl bg-gradient-to-r from-emerald-600 to-teal-600 hover:from-emerald-500 hover:to-teal-500 text-white font-black text-xs sm:text-sm shadow-lg cursor-pointer disabled:opacity-50"
                  >
                    {creatingBill ? 'Đang tạo bill...' : 'TẠO BILL CHI TIÊU & TRỪ VỐN NGÀY'}
                  </button>
                </div>
              </form>

              {/* Right: Biểu đồ tròn thống kê */}
              <div className="lg:col-span-5 space-y-3">
                <div className="flex items-center justify-between bg-slate-900/90 border border-slate-800 rounded-2xl p-2.5">
                  <span className="text-xs font-bold text-slate-300 flex items-center gap-1.5 pl-1">
                    <PieChartIcon className="w-4 h-4 text-teal-400" />
                    <span>Chế độ biểu đồ</span>
                  </span>
                  <div className="flex gap-1 bg-slate-950 p-1 rounded-xl border border-slate-800 text-[11px] font-bold">
                    <button
                      type="button"
                      onClick={() => setChartMode('day')}
                      className={cn(
                        'px-3 py-1 rounded-lg cursor-pointer',
                        chartMode === 'day' ? 'bg-teal-600 text-white' : 'text-slate-400'
                      )}
                    >
                      Ngày {selectedDate.slice(5)}
                    </button>
                    <button
                      type="button"
                      onClick={() => setChartMode('month')}
                      className={cn(
                        'px-3 py-1 rounded-lg cursor-pointer',
                        chartMode === 'month' ? 'bg-teal-600 text-white' : 'text-slate-400'
                      )}
                    >
                      Tháng {selectedMonth}
                    </button>
                  </div>
                </div>

                <FinancePieChart
                  slices={chartMode === 'day' ? overview?.dayBreakdown || [] : overview?.monthBreakdown || []}
                  totalSpent={chartMode === 'day' ? ledger?.totalSpent || 0 : overview?.monthTotalSpent || 0}
                  title={chartMode === 'day' ? `Tỷ trọng chi ngày ${selectedDate}` : `Tỷ trọng chi tháng ${selectedMonth}`}
                />

                <div className="rounded-2xl border border-slate-800 bg-slate-900/90 p-4 text-xs space-y-1.5">
                  <div className="flex items-center justify-between">
                    <div className="font-black text-slate-300 uppercase text-[11px]">
                      Tổng Hợp Vốn Chi Tháng {selectedMonth}
                    </div>
                    <span className="text-[10.5px] font-bold px-2 py-0.5 rounded-full bg-slate-800 text-teal-300">
                      {overview?.monthBillCount || 0} bill
                    </span>
                  </div>
                  <div className="flex justify-between">
                    <span className="text-slate-400">Tổng vốn đã chi tháng:</span>
                    <b className="text-white">{fmtVnd(overview?.monthTotalSpent)}</b>
                  </div>
                  <div className="flex justify-between">
                    <span className="text-slate-400">Tổng đã lấy lại vốn tháng:</span>
                    <b className="text-emerald-400">{fmtVnd(overview?.monthTotalRecovered)}</b>
                  </div>
                  <div className="flex justify-between">
                    <span className="text-slate-400">Chưa thu hồi (âm vốn tháng):</span>
                    <b className={(overview?.monthNegativeCapital || 0) > 0 ? 'text-rose-400' : 'text-emerald-400'}>
                      {fmtVnd(overview?.monthNegativeCapital)}
                    </b>
                  </div>
                  <div className="pt-1 border-t border-slate-800 space-y-1">
                    <div className="flex justify-between">
                      <span className="text-slate-400">Giảm giá đã lấy tháng:</span>
                      <b className="text-amber-400">{fmtVnd(overview?.monthTotalDiscount)}</b>
                    </div>
                    <div className="flex justify-between">
                      <span className="text-slate-400">Giảm giá chưa lấy tháng:</span>
                      <b className="text-orange-400">
                        {fmtVnd(overview?.monthTotalPendingDiscount)} ({overview?.monthPendingDiscountBillCount || 0} bill)
                      </b>
                    </div>
                    <div className="flex justify-between">
                      <span className="text-slate-400">Chi phí khác tháng (chưa trả):</span>
                      <b className="text-purple-300">{fmtVnd(overview?.monthTotalOtherExpense)}</b>
                    </div>
                    <div className="flex justify-between text-[11px] text-slate-400">
                      <span>Chi trước / Vốn HL (VNPay+POS) / MoMo:</span>
                      <span>
                        <b className="text-rose-400">{fmtVnd(overview?.monthTotalPreDiscount)}</b>
                        {' | '}
                        <b className="text-teal-300">{fmtVnd(overview?.monthTotalTwoTierRefundDiscount)}</b>
                        {' + '}
                        <b className="text-emerald-300">{fmtVnd(overview?.monthTotalRefundDiscount)}</b>
                      </span>
                    </div>
                  </div>
                </div>
              </div>
            </div>

            {/* CHI TIÊU CHI PHÍ KHÁC (TRỪ VÀO VỐN) */}
            <div className="rounded-2xl border border-purple-500/30 bg-slate-900/90 p-4 space-y-3">
              <div className="flex flex-wrap items-center justify-between gap-2">
                <div>
                  <h2 className="text-xs sm:text-sm font-black uppercase text-purple-300 flex items-center gap-2">
                    <Wallet className="w-4 h-4 text-purple-400" />
                    <span>Chi Tiêu Chi Phí Khác (Trừ Vốn Ngày {selectedDate})</span>
                  </h2>
                  <p className="text-[11px] text-slate-400 mt-0.5">
                    Ghi các khoản chi ngoài bill (VD: Tuấn mượn, xăng xe...) — tự động trừ vào vốn ngày và tổng hợp theo tháng.
                  </p>
                </div>
                <div className="flex items-center gap-3 text-xs">
                  <div className="px-3 py-1.5 rounded-xl bg-purple-950/50 border border-purple-500/30">
                    <span className="text-slate-400">Ngày: </span>
                    <b className="text-purple-300">{fmtVnd(ledger?.totalOtherExpense)}</b>
                  </div>
                  <div className="px-3 py-1.5 rounded-xl bg-slate-950 border border-slate-800">
                    <span className="text-slate-400">Tháng {selectedMonth.slice(5)}: </span>
                    <b className="text-purple-300">{fmtVnd(overview?.monthTotalOtherExpense)}</b>
                  </div>
                </div>
              </div>

              <form onSubmit={handleCreateOtherExpense} className="grid grid-cols-1 sm:grid-cols-12 gap-2.5">
                <div className="sm:col-span-4 flex gap-1.5">
                  <input
                    type="text"
                    inputMode="numeric"
                    value={otherAmountInput}
                    onChange={(e) => {
                      const n = parseDigits(e.target.value)
                      setOtherAmountInput(n > 0 ? n.toLocaleString('vi-VN') : '')
                    }}
                    placeholder="Số tiền (VD: 1.000.000)"
                    className="w-full rounded-xl border border-slate-700 bg-slate-950 px-3 py-2 text-xs font-black text-purple-300"
                  />
                  <button
                    type="button"
                    onClick={() => {
                      const n = parseDigits(otherAmountInput) * 1000
                      if (n > 0) setOtherAmountInput(n.toLocaleString('vi-VN'))
                    }}
                    className="px-2.5 rounded-xl bg-slate-800 border border-slate-700 text-xs font-black text-purple-300 hover:bg-slate-700 cursor-pointer shrink-0"
                  >
                    .000
                  </button>
                </div>

                <div className="sm:col-span-5">
                  <input
                    type="text"
                    value={otherNoteInput}
                    onChange={(e) => setOtherNoteInput(e.target.value)}
                    placeholder="Ghi chú chi phí khác (VD: Tuấn mượn, tiền xăng...)"
                    className="w-full rounded-xl border border-slate-700 bg-slate-950 px-3 py-2 text-xs text-white"
                  />
                </div>

                <div className="sm:col-span-3">
                  <button
                    type="submit"
                    disabled={creatingOther}
                    className="w-full py-2 px-3 rounded-xl bg-purple-600 hover:bg-purple-500 text-white font-black text-xs cursor-pointer disabled:opacity-50"
                  >
                    {creatingOther ? 'Đang lưu...' : '+ Ghi Chi Phí Khác'}
                  </button>
                </div>
              </form>

              {overview && overview.otherExpenses.length > 0 && (
                <div className="space-y-2 pt-1">
                  {overview.otherExpenses.map((oe) => (
                    <div
                      key={oe.id}
                      className={cn(
                        'rounded-xl border px-3.5 py-2.5 flex flex-wrap items-center justify-between gap-2 text-xs',
                        oe.isReturned
                          ? 'bg-emerald-950/20 border-emerald-800/50 opacity-75'
                          : 'bg-slate-950 border-slate-800'
                      )}
                    >
                      <div className="flex items-center gap-3 min-w-0">
                        <span className={cn('font-black text-sm', oe.isReturned ? 'line-through text-slate-400' : 'text-purple-300')}>
                          {fmtVnd(oe.amount)}
                        </span>
                        <span className="font-semibold text-white">{oe.note || 'Chi phí khác'}</span>
                        <span className="text-[10.5px] text-slate-400">{oe.createdAt}</span>
                      </div>

                      <div className="flex items-center gap-2">
                        <button
                          type="button"
                          onClick={() => handleToggleOtherReturn(oe.id)}
                          className={cn(
                            'px-2.5 py-1 rounded-lg text-[11px] font-bold border cursor-pointer transition',
                            oe.isReturned
                              ? 'bg-emerald-600/20 border-emerald-500/40 text-emerald-300'
                              : 'bg-slate-800 border-slate-700 text-slate-300 hover:bg-slate-700'
                          )}
                        >
                          {oe.isReturned ? '✅ Đã trả / Hoàn vốn' : 'Đánh dấu đã trả'}
                        </button>
                        <button
                          type="button"
                          onClick={() => handleDeleteOtherExpense(oe.id)}
                          className="p-1.5 rounded-lg text-red-400 hover:bg-red-950/60 border border-slate-800 cursor-pointer"
                          title="Xóa khoản chi khác"
                        >
                          <Trash2 className="w-3.5 h-3.5" />
                        </button>
                      </div>
                    </div>
                  ))}
                </div>
              )}
            </div>

            {/* BILLS LIST FOR SELECTED DAY OR PENDING DISCOUNT */}
            <div className="rounded-2xl border border-slate-800 bg-slate-900/90 p-4 space-y-3">
              <div className="flex flex-wrap items-center justify-between gap-2">
                <h2 className="text-xs sm:text-sm font-black uppercase text-white">
                  {billListFilter === 'pending_discount'
                    ? `Bill Chưa Lấy Được Giảm Giá Tháng ${selectedMonth} (${overview?.pendingDiscountBills.length || 0} bill)`
                    : `Danh Sách Bill Ngày ${selectedDate} (${overview?.bills.length || 0} bill)`}
                </h2>
                <div className="flex bg-slate-950 p-1 rounded-xl border border-slate-800 text-[11px] font-bold">
                  <button
                    type="button"
                    onClick={() => setBillListFilter('day')}
                    className={cn(
                      'px-3 py-1 rounded-lg cursor-pointer',
                      billListFilter === 'day' ? 'bg-teal-600 text-white' : 'text-slate-400'
                    )}
                  >
                    Bill Ngày ({overview?.bills.length || 0})
                  </button>
                  <button
                    type="button"
                    onClick={() => setBillListFilter('pending_discount')}
                    className={cn(
                      'px-3 py-1 rounded-lg cursor-pointer',
                      billListFilter === 'pending_discount' ? 'bg-orange-500 text-slate-950' : 'text-orange-300'
                    )}
                  >
                    Chưa Lấy Giảm Giá ({overview?.pendingDiscountBills.length || 0})
                  </button>
                </div>
              </div>

              {!(billListFilter === 'pending_discount' ? overview?.pendingDiscountBills : overview?.bills)?.length ? (
                <div className="py-8 text-center text-xs text-slate-400">
                  {billListFilter === 'pending_discount'
                    ? `Tất cả bill trong tháng ${selectedMonth} đều đã lấy giảm giá.`
                    : `Chưa có bill nào trong ngày ${selectedDate}.`}
                </div>
              ) : (
                <div className="space-y-2.5">
                  {(billListFilter === 'pending_discount' ? overview?.pendingDiscountBills : overview?.bills)?.map((b) => (
                    <div
                      key={b.id}
                      className={cn(
                        'rounded-2xl border p-3.5 flex flex-col sm:flex-row sm:items-center justify-between gap-3',
                        b.isRecovered
                          ? 'bg-emerald-950/20 border-emerald-800/60'
                          : 'bg-slate-950 border-slate-800'
                      )}
                    >
                      <div className="flex items-center gap-3 min-w-0">
                        {b.storeImageUrl ? (
                          <img src={b.storeImageUrl} alt={b.storeName} className="w-11 h-11 rounded-xl object-cover shrink-0" />
                        ) : (
                          <div
                            className="w-11 h-11 rounded-xl flex items-center justify-center text-white font-black text-xs shrink-0"
                            style={{ backgroundColor: b.channelColor }}
                          >
                            {b.channelName.slice(0, 3).toUpperCase()}
                          </div>
                        )}
                        <div className="min-w-0">
                          <div className="flex items-center gap-2 flex-wrap">
                            <span className="font-black text-sm text-white">{b.storeName}</span>
                            <span
                              className="text-[10px] font-bold px-2 py-0.5 rounded-full text-white"
                              style={{ backgroundColor: b.channelColor }}
                            >
                              {b.channelName}
                            </span>
                            {billListFilter === 'pending_discount' && (
                              <span className="text-[10px] font-bold px-2 py-0.5 rounded-full bg-slate-800 text-teal-300">
                                {b.date}
                              </span>
                            )}
                            <span className="text-[10px] text-slate-400">{b.createdAt}</span>
                          </div>

                          <div className="text-xs text-slate-300 mt-1 flex flex-wrap items-center gap-x-3 gap-y-1">
                            <span>
                              Chi: <b className="text-white">{fmtVnd(b.amount)}</b>
                            </span>
                            <span>
                              Giảm giá ({b.preDiscountPercent}%
                              {b.refundDiscountPercent > 0 ? ` + ${b.refundDiscountPercent}% hoàn lại` : ''}):{' '}
                              <b className="text-amber-400">{fmtVnd(b.totalDiscountAmount)}</b>
                            </span>
                          </div>

                          {/* Trạng thái Đã lấy / Chưa lấy giảm giá + Cây bút bo tròn có màu ghi chú */}
                          {b.totalDiscountAmount > 0 && (
                            <div className="mt-1.5 flex flex-wrap items-center gap-2">
                              <button
                                type="button"
                                onClick={() => handleToggleDiscountCollected(b)}
                                className={cn(
                                  'inline-flex items-center gap-1 px-2.5 py-1 rounded-full text-[11px] font-bold border cursor-pointer transition',
                                  b.isDiscountCollected
                                    ? 'bg-emerald-500/20 border-emerald-500/50 text-emerald-300 hover:bg-emerald-500/30'
                                    : 'bg-orange-500/20 border-orange-400/60 text-orange-300 hover:bg-orange-500/30'
                                )}
                                title={
                                  b.isDiscountCollected
                                    ? 'Đã cộng vào tổng giảm giá (Bấm để hoàn tác)'
                                    : 'Bấm khi đã lấy được giảm giá để + vào tổng giảm giá'
                                }
                              >
                                <CheckCircle2 className="w-3.5 h-3.5" />
                                <span>
                                  {b.isDiscountCollected ? 'Đã lấy giảm giá' : 'Chưa lấy giảm giá (Bấm để lấy)'}
                                </span>
                              </button>

                              {!b.isDiscountCollected && (
                                <button
                                  type="button"
                                  onClick={() => openDiscountNoteModal(b)}
                                  className="inline-flex items-center gap-1 px-2.5 py-1 rounded-full bg-gradient-to-r from-amber-500 to-orange-500 text-slate-950 text-[11px] font-black shadow hover:brightness-110 cursor-pointer transition"
                                  title="Ghi chú lý do chưa lấy được giảm giá (VD: phúc thiếu)"
                                >
                                  <Pencil className="w-3 h-3" />
                                  <span>{b.discountNote ? b.discountNote : 'Ghi chú'}</span>
                                </button>
                              )}

                              {b.isDiscountCollected && b.discountNote && (
                                <span className="text-[10.5px] px-2 py-0.5 rounded-full bg-slate-800 text-slate-300">
                                  📝 {b.discountNote}
                                </span>
                              )}
                            </div>
                          )}

                          {b.note && <p className="text-[11px] text-slate-400 mt-1">{b.note}</p>}
                        </div>
                      </div>

                      <div className="flex flex-wrap items-center gap-2 shrink-0">
                        {b.isRecovered ? (
                          <button
                            type="button"
                            onClick={() => handleRecoverBill(b.id, true)}
                            className="inline-flex items-center gap-1.5 px-3 py-2 rounded-xl bg-emerald-600/20 border border-emerald-500/50 text-emerald-300 text-xs font-bold hover:bg-emerald-600/30 cursor-pointer"
                            title="Bấm để hoàn tác nếu nhầm"
                          >
                            <CheckCircle2 className="w-4 h-4" />
                            <span>Đã thu đủ {fmtVnd(b.recoveredAmount)}</span>
                            <RotateCcw className="w-3 h-3 ml-1 opacity-70" />
                          </button>
                        ) : b.recoveredAmount > 0 ? (
                          <>
                            <div className="text-right mr-1">
                              <div className="text-[11px] font-bold text-amber-300">
                                Đã thu: {fmtVnd(b.recoveredAmount)} / {fmtVnd(b.amount)}
                              </div>
                              <div className="text-[10px] text-rose-400 font-semibold">
                                Còn thiếu: {fmtVnd(b.amount - b.recoveredAmount)}
                              </div>
                            </div>
                            <button
                              type="button"
                              onClick={() => openRecoverModal(b)}
                              className="inline-flex items-center gap-1.5 px-3 py-2 rounded-xl bg-amber-600 hover:bg-amber-500 text-white text-xs font-black shadow cursor-pointer"
                            >
                              <Plus className="w-3.5 h-3.5" />
                              <span>Thu Hồi Thêm</span>
                            </button>
                            <button
                              type="button"
                              onClick={() => handleRecoverBill(b.id, true)}
                              className="p-2 rounded-xl text-slate-400 hover:bg-slate-800 border border-slate-800 cursor-pointer"
                              title="Hoàn tác thu hồi bill này"
                            >
                              <RotateCcw className="w-3.5 h-3.5" />
                            </button>
                          </>
                        ) : (
                          <button
                            type="button"
                            onClick={() => openRecoverModal(b)}
                            className="inline-flex items-center gap-1.5 px-3.5 py-2 rounded-xl bg-emerald-600 hover:bg-emerald-500 text-white text-xs font-black shadow cursor-pointer"
                          >
                            <RotateCcw className="w-3.5 h-3.5" />
                            <span>Lấy Lại Vốn</span>
                          </button>
                        )}

                        <button
                          type="button"
                          onClick={() => openEditBillModal(b)}
                          className="inline-flex items-center gap-1 px-2.5 py-2 rounded-xl text-teal-300 hover:bg-teal-950/60 border border-slate-800 text-xs font-bold cursor-pointer"
                          title="Sửa số tiền hoặc % giảm giá bill này"
                        >
                          <Edit2 className="w-3.5 h-3.5" />
                          <span>Sửa</span>
                        </button>

                        <button
                          type="button"
                          onClick={() => handleDeleteBill(b.id)}
                          className="p-2 rounded-xl text-red-400 hover:bg-red-950/60 border border-slate-800 cursor-pointer"
                          title="Xóa bill"
                        >
                          <Trash2 className="w-4 h-4" />
                        </button>
                      </div>
                    </div>
                  ))}
                </div>
              )}
            </div>
          </>
        )}

        {/* TAB 2: HISTORY */}
        {activeTab === 'history' && (
          <div className="rounded-2xl border border-slate-800 bg-slate-900/90 p-4 space-y-3">
            <h2 className="text-sm font-black text-white uppercase">Lịch Sử Thu Chi Theo Ngày</h2>
            <div className="overflow-x-auto">
              <table className="w-full text-left text-xs">
                <thead className="bg-slate-950 text-slate-400 uppercase text-[10.5px] border-b border-slate-800">
                  <tr>
                    <th className="py-2.5 px-3">Ngày</th>
                    <th className="py-2.5 px-3">Vốn Ngày</th>
                    <th className="py-2.5 px-3">Vốn Ngâm</th>
                    <th className="py-2.5 px-3">Đã Chi / Thu Hồi</th>
                    <th className="py-2.5 px-3">Âm Vốn</th>
                    <th className="py-2.5 px-3">Chi Phí Khác</th>
                    <th className="py-2.5 px-3">Giảm Giá Ngày</th>
                    <th className="py-2.5 px-3 text-right">Xem</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-800">
                  {overview?.history.map((h) => (
                    <tr key={h.date} className="hover:bg-slate-800/40">
                      <td className="py-2.5 px-3 font-bold text-white">{h.date}</td>
                      <td className="py-2.5 px-3 text-emerald-300 font-bold">{fmtVnd(h.capital)}</td>
                      <td className="py-2.5 px-3 text-amber-300">
                        <div>{fmtVnd(h.heldCapital)}</div>
                        {h.heldNote && <div className="text-[10px] text-slate-400">{h.heldNote}</div>}
                      </td>
                      <td className="py-2.5 px-3">
                        {h.totalSpent.toLocaleString('vi-VN')} /{' '}
                        <span className="text-emerald-400">{h.totalRecovered.toLocaleString('vi-VN')}</span>
                      </td>
                      <td className="py-2.5 px-3 font-bold text-rose-400">
                        {h.negativeCapital > 0 ? fmtVnd(h.negativeCapital) : '0 đ'}
                      </td>
                      <td className="py-2.5 px-3 font-bold text-purple-300">
                        {h.totalOtherExpense > 0 ? fmtVnd(h.totalOtherExpense) : '0 đ'}
                      </td>
                      <td className="py-2.5 px-3 font-bold text-amber-400">{fmtVnd(h.totalDiscount)}</td>
                      <td className="py-2.5 px-3 text-right">
                        <button
                          onClick={() => {
                            setSelectedDate(h.date)
                            setSelectedMonth(h.date.slice(0, 7))
                            setActiveTab('ledger')
                          }}
                          className="px-2.5 py-1 rounded-lg bg-teal-600 text-white text-[11px] font-bold cursor-pointer"
                        >
                          Mở Ngày ({h.billCount})
                        </button>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </div>
        )}

        {/* TAB 3: CHANNELS & STORES MANAGEMENT */}
        {activeTab === 'catalog' && (
          <div className="space-y-4">
            <div className="flex items-center justify-between">
              <h2 className="text-sm font-black text-white uppercase">
                Quản Lý Sản Phẩm Chi (Ví/POS) & Cửa Hàng Con
              </h2>
              <button
                onClick={() => openChannelModal()}
                className="px-3.5 py-2 rounded-xl bg-emerald-600 hover:bg-emerald-500 text-white text-xs font-bold flex items-center gap-1.5 cursor-pointer"
              >
                <Plus className="w-4 h-4" />
                <span>Thêm Sản Phẩm Chi</span>
              </button>
            </div>

            <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
              {overview?.channels.map((ch) => (
                <div key={ch.id} className="rounded-2xl border border-slate-800 bg-slate-900/90 p-4 space-y-3">
                  <div className="flex items-center justify-between gap-2 pb-2 border-b border-slate-800">
                    <div className="flex items-center gap-2.5">
                      {ch.imageUrl ? (
                        <img src={ch.imageUrl} alt={ch.name} className="w-10 h-10 rounded-xl object-cover" />
                      ) : (
                        <div
                          className="w-10 h-10 rounded-xl flex items-center justify-center text-white font-black text-xs"
                          style={{ backgroundColor: ch.color }}
                        >
                          {ch.name.slice(0, 3).toUpperCase()}
                        </div>
                      )}
                      <div>
                        <div className="font-black text-sm text-white flex items-center gap-2">
                          <span>{ch.name}</span>
                          {ch.isTwoTierDiscount && (
                            <span className="text-[10px] px-2 py-0.5 rounded-full bg-amber-500/20 text-amber-300 border border-amber-500/30">
                              2 loại giảm giá (POS)
                            </span>
                          )}
                        </div>
                        <div className="text-[10.5px] text-slate-400">
                          Gợi ý %: {ch.discountPresets.join('%, ')}%
                          {ch.isTwoTierDiscount ? ` | Hoàn lại: ${ch.refundPresets.join('%, ')}%` : ''}
                        </div>
                      </div>
                    </div>

                    <div className="flex items-center gap-1">
                      <button
                        onClick={() => openChannelModal(ch)}
                        className="p-1.5 rounded-lg text-teal-400 hover:bg-slate-800 cursor-pointer"
                        title="Sửa danh mục"
                      >
                        <Edit2 className="w-4 h-4" />
                      </button>
                      <button
                        onClick={async () => {
                          if (!confirm(`Xóa sản phẩm ${ch.name}?`)) return
                          await financeApi.deleteChannel(ch.id)
                          await loadData()
                        }}
                        className="p-1.5 rounded-lg text-red-400 hover:bg-slate-800 cursor-pointer"
                        title="Xóa danh mục"
                      >
                        <Trash2 className="w-4 h-4" />
                      </button>
                    </div>
                  </div>

                  {/* Stores inside this channel */}
                  <div className="space-y-2">
                    <div className="flex items-center justify-between">
                      <span className="text-[11px] font-bold text-slate-400">
                        Cửa hàng trực thuộc ({ch.stores.length})
                      </span>
                      <button
                        onClick={() => openStoreModal(ch.id)}
                        className="text-[11px] font-bold text-emerald-400 hover:underline cursor-pointer"
                      >
                        + Thêm Cửa Hàng
                      </button>
                    </div>

                    {ch.stores.map((st) => (
                      <div
                        key={st.id}
                        className="flex items-center justify-between gap-2 p-2.5 rounded-xl bg-slate-950 border border-slate-800"
                      >
                        <div className="flex items-center gap-2.5 min-w-0">
                          {st.imageUrl ? (
                            <img src={st.imageUrl} alt={st.name} className="w-9 h-9 rounded-lg object-cover shrink-0" />
                          ) : (
                            <div className="w-9 h-9 rounded-lg bg-slate-800 flex items-center justify-center shrink-0">
                              <Store className="w-4 h-4 text-teal-400" />
                            </div>
                          )}
                          <div className="min-w-0">
                            <div className="text-xs font-bold text-white truncate">{st.name}</div>
                            <div className="text-[10px] text-slate-400 truncate">
                              {st.description || 'Chưa có mô tả'}
                            </div>
                          </div>
                        </div>

                        <div className="flex items-center gap-1 shrink-0">
                          <button
                            onClick={() => openStoreModal(ch.id, st)}
                            className="p-1.5 rounded-lg text-teal-400 hover:bg-slate-800 cursor-pointer"
                          >
                            <Edit2 className="w-3.5 h-3.5" />
                          </button>
                          <button
                            onClick={async () => {
                              if (!confirm(`Xóa cửa hàng ${st.name}?`)) return
                              await financeApi.deleteStore(st.id)
                              await loadData()
                            }}
                            className="p-1.5 rounded-lg text-red-400 hover:bg-slate-800 cursor-pointer"
                          >
                            <Trash2 className="w-3.5 h-3.5" />
                          </button>
                        </div>
                      </div>
                    ))}
                  </div>
                </div>
              ))}
            </div>
          </div>
        )}
      </main>

      {/* CHANNEL MODAL */}
      {showChannelModal && (
        <div className="fixed inset-0 z-50 bg-slate-950/80 backdrop-blur-sm flex items-center justify-center p-4">
          <form
            onSubmit={handleSaveChannel}
            className="w-full max-w-md rounded-2xl border border-slate-700 bg-slate-900 p-5 space-y-3"
          >
            <div className="flex items-center justify-between">
              <h3 className="text-sm font-black text-white">
                {editingChannel ? 'Sửa Sản Phẩm Chi' : 'Thêm Sản Phẩm Chi Mới'}
              </h3>
              <button type="button" onClick={() => setShowChannelModal(false)} className="text-slate-400">
                <X className="w-5 h-5" />
              </button>
            </div>

            <input
              type="text"
              required
              placeholder="Tên sản phẩm chi (VD: MoMo, VNPay, POS...)"
              value={chName}
              onChange={(e) => setChName(e.target.value)}
              className="w-full rounded-xl border border-slate-700 bg-slate-950 px-3 py-2 text-xs text-white"
            />

            <div className="flex items-center gap-3">
              <label className="text-xs text-slate-300">Màu đại diện:</label>
              <input type="color" value={chColor} onChange={(e) => setChColor(e.target.value)} className="h-8 w-12 rounded cursor-pointer" />
              <label className="ml-auto cursor-pointer px-3 py-1.5 rounded-xl bg-slate-800 border border-slate-700 text-xs font-bold text-teal-300 flex items-center gap-1.5">
                <Upload className="w-3.5 h-3.5" />
                <span>Tải ảnh logo</span>
                <input type="file" accept="image/*" className="hidden" onChange={(e) => handleUploadImageFor(e, setChImageUrl)} />
              </label>
            </div>
            {chImageUrl && <img src={chImageUrl} alt="Logo" className="w-12 h-12 rounded-xl object-cover" />}

            <label className="flex items-center gap-2 text-xs text-slate-200 cursor-pointer">
              <input type="checkbox" checked={chTwoTier} onChange={(e) => setChTwoTier(e.target.checked)} />
              <span>Bật 2 loại giảm giá (Chi trước % + Hoàn lại % như POS)</span>
            </label>

            <div>
              <label className="block text-[11px] text-slate-400 mb-1">Gợi ý nhanh % (cách nhau bởi dấu phẩy):</label>
              <input
                type="text"
                value={chPresetsStr}
                onChange={(e) => setChPresetsStr(e.target.value)}
                placeholder="1.17, 1.2, 1.35"
                className="w-full rounded-xl border border-slate-700 bg-slate-950 px-3 py-2 text-xs text-white"
              />
            </div>

            {chTwoTier && (
              <div>
                <label className="block text-[11px] text-slate-400 mb-1">Gợi ý nhanh % hoàn lại:</label>
                <input
                  type="text"
                  value={chRefundPresetsStr}
                  onChange={(e) => setChRefundPresetsStr(e.target.value)}
                  placeholder="0.8, 0.83, 0.9"
                  className="w-full rounded-xl border border-slate-700 bg-slate-950 px-3 py-2 text-xs text-white"
                />
              </div>
            )}

            <button type="submit" className="w-full py-2.5 rounded-xl bg-emerald-600 text-white font-bold text-xs cursor-pointer">
              Lưu Sản Phẩm Chi
            </button>
          </form>
        </div>
      )}

      {/* STORE MODAL */}
      {showStoreModal && (
        <div className="fixed inset-0 z-50 bg-slate-950/80 backdrop-blur-sm flex items-center justify-center p-4">
          <form
            onSubmit={handleSaveStore}
            className="w-full max-w-md rounded-2xl border border-slate-700 bg-slate-900 p-5 space-y-3"
          >
            <div className="flex items-center justify-between">
              <h3 className="text-sm font-black text-white">
                {editingStore ? 'Sửa Thông Tin Cửa Hàng' : 'Thêm Cửa Hàng Mới'}
              </h3>
              <button type="button" onClick={() => setShowStoreModal(false)} className="text-slate-400">
                <X className="w-5 h-5" />
              </button>
            </div>

            <input
              type="text"
              required
              placeholder="Tên cửa hàng (VD: TAP HOA HN)"
              value={stName}
              onChange={(e) => setStName(e.target.value)}
              className="w-full rounded-xl border border-slate-700 bg-slate-950 px-3 py-2 text-xs text-white"
            />

            <textarea
              rows={2}
              placeholder="Mô tả cửa hàng..."
              value={stDesc}
              onChange={(e) => setStDesc(e.target.value)}
              className="w-full rounded-xl border border-slate-700 bg-slate-950 px-3 py-2 text-xs text-white"
            />

            <div className="grid grid-cols-2 gap-2">
              <div>
                <label className="block text-[10.5px] text-slate-400 mb-1">% Giảm giá mặc định:</label>
                <input
                  type="text"
                  value={stPreDef}
                  onChange={(e) => setStPreDef(e.target.value)}
                  className="w-full rounded-xl border border-slate-700 bg-slate-950 px-3 py-2 text-xs text-white"
                />
              </div>
              <div>
                <label className="block text-[10.5px] text-slate-400 mb-1">% Hoàn lại mặc định:</label>
                <input
                  type="text"
                  value={stRefDef}
                  onChange={(e) => setStRefDef(e.target.value)}
                  className="w-full rounded-xl border border-slate-700 bg-slate-950 px-3 py-2 text-xs text-white"
                />
              </div>
            </div>

            <div className="flex items-center gap-3">
              <label className="cursor-pointer px-3 py-1.5 rounded-xl bg-slate-800 border border-slate-700 text-xs font-bold text-teal-300 flex items-center gap-1.5">
                <Upload className="w-3.5 h-3.5" />
                <span>Tải ảnh cửa hàng</span>
                <input type="file" accept="image/*" className="hidden" onChange={(e) => handleUploadImageFor(e, setStImageUrl)} />
              </label>
              {stImageUrl && <img src={stImageUrl} alt="Store" className="w-12 h-12 rounded-xl object-cover" />}
            </div>

            <button type="submit" className="w-full py-2.5 rounded-xl bg-emerald-600 text-white font-bold text-xs cursor-pointer">
              Lưu Cửa Hàng
            </button>
          </form>
        </div>
      )}

      {/* MODAL: LẤY LẠI VỐN TỪNG PHẦN HOẶC TOÀN BỘ */}
      {recoverBillTarget && (
        <div className="fixed inset-0 z-50 bg-black/75 flex items-center justify-center p-4">
          <form
            onSubmit={handleConfirmPartialRecover}
            className="w-full max-w-md rounded-2xl border border-slate-700 bg-slate-900 p-5 space-y-4"
          >
            <div className="flex items-center justify-between">
              <h3 className="text-sm font-black text-white">
                Lấy Lại Vốn — {recoverBillTarget.storeName}
              </h3>
              <button type="button" onClick={() => setRecoverBillTarget(null)} className="cursor-pointer">
                <X className="w-4 h-4 text-slate-400" />
              </button>
            </div>

            <div className="rounded-xl bg-slate-950 border border-slate-800 p-3 text-xs space-y-1">
              <div className="flex justify-between">
                <span className="text-slate-400">Tổng tiền Bill:</span>
                <b className="text-white">{fmtVnd(recoverBillTarget.amount)}</b>
              </div>
              <div className="flex justify-between">
                <span className="text-slate-400">Đã thu hồi trước đó:</span>
                <b className="text-emerald-400">{fmtVnd(recoverBillTarget.recoveredAmount)}</b>
              </div>
              <div className="flex justify-between pt-1 border-t border-slate-800">
                <span className="text-slate-300 font-bold">Còn lại chưa thu:</span>
                <b className="text-rose-400">
                  {fmtVnd(Math.max(0, recoverBillTarget.amount - recoverBillTarget.recoveredAmount))}
                </b>
              </div>
            </div>

            <div>
              <label className="block text-[11px] font-bold text-slate-300 mb-1">
                Nhập số tiền muốn thu hồi đợt này (VD: 6.000.000)
              </label>
              <div className="flex gap-1.5">
                <input
                  type="text"
                  inputMode="numeric"
                  value={recoverAmountInput}
                  onChange={(e) => {
                    const n = parseDigits(e.target.value)
                    setRecoverAmountInput(n > 0 ? n.toLocaleString('vi-VN') : '')
                  }}
                  placeholder="6.000.000"
                  className="w-full rounded-xl border border-slate-700 bg-slate-950 px-3 py-2 text-sm font-black text-emerald-300"
                  autoFocus
                />
                <button
                  type="button"
                  onClick={() => {
                    const n = parseDigits(recoverAmountInput) * 1000
                    if (n > 0) setRecoverAmountInput(n.toLocaleString('vi-VN'))
                  }}
                  className="px-3 rounded-xl bg-slate-800 border border-slate-700 text-xs font-black text-teal-300 hover:bg-slate-700 cursor-pointer shrink-0"
                >
                  .000
                </button>
              </div>
            </div>

            <div className="grid grid-cols-2 gap-2">
              <button
                type="button"
                disabled={recoverSubmitting}
                onClick={async () => {
                  const rem = Math.max(0, recoverBillTarget.amount - recoverBillTarget.recoveredAmount)
                  setRecoverSubmitting(true)
                  try {
                    await financeApi.recoverBill(recoverBillTarget.id, false, rem, true)
                    setRecoverBillTarget(null)
                    await loadData()
                  } finally {
                    setRecoverSubmitting(false)
                  }
                }}
                className="py-2.5 rounded-xl bg-slate-800 hover:bg-slate-700 border border-slate-700 text-emerald-300 font-bold text-xs cursor-pointer disabled:opacity-50"
              >
                Thu Đủ Phần Còn Lại
              </button>
              <button
                type="submit"
                disabled={recoverSubmitting}
                className="py-2.5 rounded-xl bg-emerald-600 hover:bg-emerald-500 text-white font-black text-xs cursor-pointer disabled:opacity-50"
              >
                {recoverSubmitting ? 'Đang lưu...' : 'Xác Nhận Thu Hồi'}
              </button>
            </div>
          </form>
        </div>
      )}

      {/* MODAL: GHI CHÚ GIẢM GIÁ CHƯA LẤY ĐƯỢC */}
      {discountNoteTarget && (
        <div className="fixed inset-0 z-50 bg-black/75 flex items-center justify-center p-4">
          <form
            onSubmit={handleSaveDiscountNote}
            className="w-full max-w-md rounded-2xl border border-orange-500/40 bg-slate-900 p-5 space-y-4"
          >
            <div className="flex items-center justify-between">
              <h3 className="text-sm font-black text-white flex items-center gap-2">
                <span className="p-1.5 rounded-full bg-gradient-to-r from-amber-500 to-orange-500 text-slate-950">
                  <Pencil className="w-3.5 h-3.5" />
                </span>
                <span>Ghi Chú Giảm Giá — {discountNoteTarget.storeName}</span>
              </h3>
              <button type="button" onClick={() => setDiscountNoteTarget(null)} className="cursor-pointer">
                <X className="w-4 h-4 text-slate-400" />
              </button>
            </div>

            <div className="text-xs text-slate-300 bg-slate-950 border border-slate-800 rounded-xl p-3 flex justify-between">
              <span>Tiền giảm giá chưa lấy:</span>
              <b className="text-orange-400">{fmtVnd(discountNoteTarget.totalDiscountAmount)}</b>
            </div>

            <div>
              <label className="block text-[11px] font-bold text-slate-300 mb-1.5">
                Nhập ghi chú (VD: phúc thiếu):
              </label>
              <input
                type="text"
                value={discountNoteInput}
                onChange={(e) => setDiscountNoteInput(e.target.value)}
                placeholder="VD: phúc thiếu, chờ hoàn POS..."
                className="w-full rounded-xl border border-slate-700 bg-slate-950 px-3 py-2 text-xs text-white"
                autoFocus
              />
              <div className="flex flex-wrap gap-1.5 mt-2">
                {['phúc thiếu', 'chờ hoàn POS', 'chờ đối soát'].map((preset) => (
                  <button
                    key={preset}
                    type="button"
                    onClick={() => setDiscountNoteInput(preset)}
                    className="px-2.5 py-1 rounded-full bg-slate-800 hover:bg-slate-700 border border-slate-700 text-[11px] text-amber-300 font-semibold cursor-pointer"
                  >
                    + {preset}
                  </button>
                ))}
              </div>
            </div>

            <button
              type="submit"
              disabled={discountNoteSaving}
              className="w-full py-2.5 rounded-xl bg-gradient-to-r from-amber-500 to-orange-500 text-slate-950 font-black text-xs cursor-pointer disabled:opacity-50"
            >
              {discountNoteSaving ? 'Đang lưu...' : 'Lưu Ghi Chú'}
            </button>
          </form>
        </div>
      )}

      {/* MODAL: SỬA BILL & CHỈNH LẠI % GIẢM GIÁ */}
      {editingBill && (() => {
        const editCh = overview?.channels.find((c) => c.id === editingBill.channelId)
        const editAmt = parseDigits(editBillAmountInput)
        const editPre = parseFloat(editBillPrePctInput.replace(',', '.')) || 0
        const editRef = editCh?.isTwoTierDiscount ? parseFloat(editBillRefPctInput.replace(',', '.')) || 0 : 0
        const editPreAmt = Math.round((editAmt * editPre) / 100)
        const editRefAmt = Math.round((editAmt * editRef) / 100)

        return (
          <div className="fixed inset-0 z-50 bg-black/75 flex items-center justify-center p-4">
            <form
              onSubmit={handleSaveEditBill}
              className="w-full max-w-md rounded-2xl border border-teal-500/40 bg-slate-900 p-5 space-y-4"
            >
              <div className="flex items-center justify-between">
                <h3 className="text-sm font-black text-white flex items-center gap-2">
                  <Edit2 className="w-4 h-4 text-teal-400" />
                  <span>Sửa Bill — {editingBill.storeName} ({editingBill.channelName})</span>
                </h3>
                <button type="button" onClick={() => setEditingBill(null)} className="cursor-pointer">
                  <X className="w-4 h-4 text-slate-400" />
                </button>
              </div>

              <div>
                <label className="block text-[11px] font-bold text-slate-300 mb-1">
                  Số tiền chi (VD: 5.000.000):
                </label>
                <div className="flex gap-1.5">
                  <input
                    type="text"
                    inputMode="numeric"
                    value={editBillAmountInput}
                    onChange={(e) => {
                      const n = parseDigits(e.target.value)
                      setEditBillAmountInput(n > 0 ? n.toLocaleString('vi-VN') : '')
                    }}
                    className="w-full rounded-xl border border-slate-700 bg-slate-950 px-3 py-2 text-sm font-black text-white"
                  />
                  <button
                    type="button"
                    onClick={() => {
                      const n = parseDigits(editBillAmountInput) * 1000
                      if (n > 0) setEditBillAmountInput(n.toLocaleString('vi-VN'))
                    }}
                    className="px-3 rounded-xl bg-slate-800 border border-slate-700 text-xs font-black text-teal-300 hover:bg-slate-700 cursor-pointer shrink-0"
                  >
                    .000
                  </button>
                </div>
              </div>

              <div className={cn('grid gap-3', editCh?.isTwoTierDiscount ? 'grid-cols-2' : 'grid-cols-1')}>
                <div>
                  <label className="block text-[11px] font-bold text-slate-300 mb-1">
                    {editCh?.isTwoTierDiscount ? '% Chi trước:' : '% Giảm giá:'}
                  </label>
                  <input
                    type="text"
                    value={editBillPrePctInput}
                    onChange={(e) => setEditBillPrePctInput(e.target.value)}
                    className="w-full rounded-xl border border-slate-700 bg-slate-950 px-3 py-2 text-sm font-black text-amber-300"
                  />
                  {editCh && editCh.discountPresets.length > 0 && (
                    <div className="flex flex-wrap gap-1 mt-1.5">
                      {editCh.discountPresets.map((p) => (
                        <button
                          key={p}
                          type="button"
                          onClick={() => setEditBillPrePctInput(String(p))}
                          className="px-2 py-0.5 rounded-lg bg-slate-800 hover:bg-slate-700 text-[10.5px] font-bold text-amber-300 cursor-pointer"
                        >
                          {p}%
                        </button>
                      ))}
                    </div>
                  )}
                </div>

                {editCh?.isTwoTierDiscount && (
                  <div>
                    <label className="block text-[11px] font-bold text-slate-300 mb-1">% Hoàn lại:</label>
                    <input
                      type="text"
                      value={editBillRefPctInput}
                      onChange={(e) => setEditBillRefPctInput(e.target.value)}
                      className="w-full rounded-xl border border-slate-700 bg-slate-950 px-3 py-2 text-sm font-black text-emerald-300"
                    />
                    {editCh.refundPresets.length > 0 && (
                      <div className="flex flex-wrap gap-1 mt-1.5">
                        {editCh.refundPresets.map((p) => (
                          <button
                            key={p}
                            type="button"
                            onClick={() => setEditBillRefPctInput(String(p))}
                            className="px-2 py-0.5 rounded-lg bg-slate-800 hover:bg-slate-700 text-[10.5px] font-bold text-emerald-300 cursor-pointer"
                          >
                            {p}%
                          </button>
                        ))}
                      </div>
                    )}
                  </div>
                )}
              </div>

              <div className="rounded-xl bg-slate-950 border border-slate-800 p-3 text-xs space-y-1">
                <div className="flex justify-between">
                  <span className="text-slate-400">
                    {editCh?.isTwoTierDiscount ? 'Giảm giá chi trước:' : 'Tiền giảm giá:'}
                  </span>
                  <b className="text-amber-300">{fmtVnd(editPreAmt)}</b>
                </div>
                {editCh?.isTwoTierDiscount && (
                  <div className="flex justify-between">
                    <span className="text-slate-400">Giảm giá hoàn lại:</span>
                    <b className="text-emerald-300">{fmtVnd(editRefAmt)}</b>
                  </div>
                )}
                <div className="flex justify-between pt-1 border-t border-slate-800">
                  <span className="font-bold text-white">Tổng giảm giá mới:</span>
                  <b className="text-amber-400">{fmtVnd(editPreAmt + editRefAmt)}</b>
                </div>
              </div>

              <div>
                <label className="block text-[11px] font-bold text-slate-300 mb-1">Ghi chú bill:</label>
                <input
                  type="text"
                  value={editBillNoteInput}
                  onChange={(e) => setEditBillNoteInput(e.target.value)}
                  placeholder="Ghi chú bill (tùy chọn)..."
                  className="w-full rounded-xl border border-slate-700 bg-slate-950 px-3 py-2 text-xs text-white"
                />
              </div>

              <button
                type="submit"
                disabled={savingEditBill}
                className="w-full py-2.5 rounded-xl bg-teal-600 hover:bg-teal-500 text-white font-black text-xs cursor-pointer disabled:opacity-50"
              >
                {savingEditBill ? 'Đang lưu...' : 'Lưu Thay Đổi Bill'}
              </button>
            </form>
          </div>
        )
      })()}
    </div>
  )
}
