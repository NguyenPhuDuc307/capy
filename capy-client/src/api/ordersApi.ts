import axiosClient from "./axiosClient";

export interface OrderDetail {
    id: number;
    productId: number;
    productName?: string;
}

export interface Order {
    id: number;
    orderCode?: string;
    customerId: number;
    customerName?: string;
    customerEmail?: string;
    status?: string;
    invoiceFilePath?: string;
    orderDetails?: OrderDetail[];
}

export interface OrderCreateRequest {
    orderCode?: string;
    customerId: number;
    productIds?: number[];
    invoiceFile?: File;
}

export interface OrderUpdateRequest {
    orderCode?: string;
    customerId: number;
    status?: string;
    productIds?: number[];
    invoiceFile?: File;
}

export interface OrderSearchParams {
    q?: string;
    status?: string;
    customerId?: number;
}

export const ordersApi = {
    getOrders: (params?: OrderSearchParams) => {
        return axiosClient.get<Order[]>("/orders", { params });
    },

    getOrder: (id: number) => {
        return axiosClient.get<Order>(`/orders/${id}`);
    },

    createOrder: (orderData: OrderCreateRequest) => {
        const formData = new FormData();

        if (orderData.orderCode) {
            formData.append('orderCode', orderData.orderCode);
        }
        formData.append('customerId', orderData.customerId.toString());

        if (orderData.productIds) {
            orderData.productIds.forEach((productId, index) => {
                formData.append(`productIds[${index}]`, productId.toString());
            });
        }

        if (orderData.invoiceFile) {
            formData.append('invoiceFile', orderData.invoiceFile);
        }

        return axiosClient.post<{ id: number; orderCode: string }>("/orders", formData, {
            headers: {
                'Content-Type': 'multipart/form-data',
            },
        });
    },

    updateOrder: (id: number, orderData: OrderUpdateRequest) => {
        const formData = new FormData();

        if (orderData.orderCode) {
            formData.append('orderCode', orderData.orderCode);
        }
        formData.append('customerId', orderData.customerId.toString());

        if (orderData.status) {
            formData.append('status', orderData.status);
        }

        if (orderData.productIds) {
            orderData.productIds.forEach((productId, index) => {
                formData.append(`productIds[${index}]`, productId.toString());
            });
        }

        if (orderData.invoiceFile) {
            formData.append('invoiceFile', orderData.invoiceFile);
        }

        return axiosClient.put(`/orders/${id}`, formData, {
            headers: {
                'Content-Type': 'multipart/form-data',
            },
        });
    },

    deleteOrder: (id: number) => {
        return axiosClient.delete(`/orders/${id}`);
    },

    updateOrderStatus: (id: number, status: string) => {
        return axiosClient.put(`/orders/${id}/status`, JSON.stringify(status), {
            headers: {
                'Content-Type': 'application/json',
            },
        });
    },

    downloadInvoice: (id: number) => {
        return axiosClient.get(`/orders/${id}/invoice`, {
            responseType: 'blob',
        });
    },
};