import axiosClient from './axiosClient'

export interface FinanceStore {
  id: number
  channelId: number
  name: string
  description?: string | null
  imageUrl?: string | null
  defaultPreDiscountPercent: number
  defaultRefundDiscountPercent: number
}

export interface FinanceChannel {
  id: number
  name: string
  code: string
  color: string
  imageUrl?: string | null
  isTwoTierDiscount: boolean
  discountPresets: number[]
  refundPresets: number[]
  sortOrder: number
  stores: FinanceStore[]
}

export interface FinanceDailyLedger {
  date: string
  capital: number
  heldCapital: number
  heldNote?: string | null
  totalSpent: number
  totalRecovered: number
  negativeCapital: number
  remainingCapital: number
  totalPreDiscount: number
  totalTwoTierRefundDiscount: number
  totalRefundDiscount: number
  totalDiscount: number
  totalPendingDiscount: number
  pendingDiscountBillCount: number
  totalOtherExpense: number
  otherExpenseCount: number
  billCount: number
}

export interface FinanceBill {
  id: number
  date: string
  channelId: number
  channelName: string
  channelColor: string
  storeId?: number | null
  storeName: string
  storeImageUrl?: string | null
  amount: number
  preDiscountPercent: number
  preDiscountAmount: number
  refundDiscountPercent: number
  refundDiscountAmount: number
  totalDiscountAmount: number
  isRecovered: boolean
  recoveredAmount: number
  recoveredAt?: string | null
  isDiscountCollected: boolean
  discountNote?: string | null
  discountCollectedAt?: string | null
  note?: string | null
  createdAt: string
}

export interface FinanceOtherExpense {
  id: number
  date: string
  amount: number
  note: string
  isReturned: boolean
  createdAt: string
}

export interface ChannelPieSlice {
  channelId: number
  channelName: string
  color: string
  totalAmount: number
  totalDiscount: number
  billCount: number
  percentage: number
}

export interface FinanceOverviewResponse {
  date: string
  month: string
  ledger: FinanceDailyLedger
  bills: FinanceBill[]
  channels: FinanceChannel[]
  dayBreakdown: ChannelPieSlice[]
  monthBreakdown: ChannelPieSlice[]
  monthTotalSpent: number
  monthTotalRecovered: number
  monthNegativeCapital: number
  monthTotalPreDiscount: number
  monthTotalTwoTierRefundDiscount: number
  monthTotalRefundDiscount: number
  monthTotalDiscount: number
  monthTotalPendingDiscount: number
  monthPendingDiscountBillCount: number
  monthTotalOtherExpense: number
  monthBillCount: number
  pendingDiscountBills: FinanceBill[]
  otherExpenses: FinanceOtherExpense[]
  history: FinanceDailyLedger[]
}

export const financeApi = {
  getOverview(date: string, month?: string): Promise<FinanceOverviewResponse> {
    const params = new URLSearchParams({ date })
    if (month) params.append('month', month)
    return axiosClient.get<any, FinanceOverviewResponse>(`/finance/overview?${params.toString()}`)
  },

  updateLedger(data: { date: string; capital: number; heldCapital: number; heldNote?: string }): Promise<FinanceDailyLedger> {
    return axiosClient.put<any, FinanceDailyLedger>('/finance/ledger', data)
  },

  createBill(data: {
    date: string
    channelId: number
    storeId?: number | null
    storeName?: string
    amount: number
    preDiscountPercent: number
    refundDiscountPercent: number
    note?: string
  }): Promise<FinanceBill> {
    return axiosClient.post<any, FinanceBill>('/finance/bills', data)
  },

  updateBill(
    billId: number,
    data: {
      amount: number
      preDiscountPercent: number
      refundDiscountPercent: number
      note?: string
    }
  ): Promise<FinanceBill> {
    return axiosClient.put<any, FinanceBill>(`/finance/bills/${billId}`, data)
  },

  recoverBill(
    billId: number,
    undo = false,
    recoveredAmount?: number,
    addToExisting = false
  ): Promise<FinanceBill> {
    return axiosClient.post<any, FinanceBill>(`/finance/bills/${billId}/recover`, {
      undo,
      recoveredAmount,
      addToExisting,
    })
  },

  collectDiscount(
    billId: number,
    isCollected: boolean,
    discountNote?: string
  ): Promise<FinanceBill> {
    return axiosClient.post<any, FinanceBill>(`/finance/bills/${billId}/discount-collect`, {
      isCollected,
      discountNote,
    })
  },

  deleteBill(billId: number): Promise<void> {
    return axiosClient.delete(`/finance/bills/${billId}`)
  },

  createOtherExpense(data: { date: string; amount: number; note: string }): Promise<FinanceOtherExpense> {
    return axiosClient.post<any, FinanceOtherExpense>('/finance/other-expenses', data)
  },

  toggleOtherExpenseReturn(id: number): Promise<FinanceOtherExpense> {
    return axiosClient.post<any, FinanceOtherExpense>(`/finance/other-expenses/${id}/toggle-return`, {})
  },

  deleteOtherExpense(id: number): Promise<void> {
    return axiosClient.delete(`/finance/other-expenses/${id}`)
  },

  createChannel(data: {
    name: string
    code?: string
    color?: string
    imageUrl?: string | null
    isTwoTierDiscount: boolean
    discountPresets?: number[]
    refundPresets?: number[]
  }): Promise<FinanceChannel> {
    return axiosClient.post<any, FinanceChannel>('/finance/channels', data)
  },

  updateChannel(
    id: number,
    data: {
      name: string
      code?: string
      color?: string
      imageUrl?: string | null
      isTwoTierDiscount: boolean
      discountPresets?: number[]
      refundPresets?: number[]
    }
  ): Promise<FinanceChannel> {
    return axiosClient.put<any, FinanceChannel>(`/finance/channels/${id}`, data)
  },

  deleteChannel(id: number): Promise<void> {
    return axiosClient.delete(`/finance/channels/${id}`)
  },

  createStore(data: {
    channelId: number
    name: string
    description?: string
    imageUrl?: string | null
    defaultPreDiscountPercent: number
    defaultRefundDiscountPercent: number
  }): Promise<FinanceStore> {
    return axiosClient.post<any, FinanceStore>('/finance/stores', data)
  },

  updateStore(
    id: number,
    data: {
      channelId: number
      name: string
      description?: string
      imageUrl?: string | null
      defaultPreDiscountPercent: number
      defaultRefundDiscountPercent: number
    }
  ): Promise<FinanceStore> {
    return axiosClient.put<any, FinanceStore>(`/finance/stores/${id}`, data)
  },

  deleteStore(id: number): Promise<void> {
    return axiosClient.delete(`/finance/stores/${id}`)
  },
}
