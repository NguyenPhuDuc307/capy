import axiosClient from "./axiosClient";

export interface Order {
    id?: number;
    orderCode: string;
    customerId: number;
    customer?: {
        id: number;
        name: string;
        email: string;
        phone: string;
        address: string;
    };
    invoiceFileUrl?: string;
    status: string;
}

export const ordersApi = {
    getOrders: () => {
        return axiosClient.get<Order[]>("/orders");
    },

    getOrder: (id: number) => {
        return axiosClient.get<Order>(`/orders/${id}`);
    },

    createOrder: (order: Omit<Order, 'id' | 'customer'>) => {
        return axiosClient.post<Order>("/orders", order);
    },

    updateOrder: (id: number, order: Omit<Order, 'id' | 'customer'>) => {
        return axiosClient.put(`/orders/${id}`, order);
    },

    deleteOrder: (id: number) => {
        return axiosClient.delete(`/orders/${id}`);
    }
};