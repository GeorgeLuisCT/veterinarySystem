export interface SaleSummaryLine {
    saleId: string;
    itemDescription: string;
    quantity: number;
    unitPrice: number;
    totalAmount: number;
    soldAt: string;
    document: string;
}
