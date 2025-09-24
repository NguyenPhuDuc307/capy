import axiosClient from "./axiosClient";

export interface Customer {
    id?: number;
    name: string;
    email: string;
    phone: string;
    address: string;
}

export const customersApi = {
    getCustomers: (q?: string) => {
        const params = q ? { q } : undefined;
        return axiosClient.get<Customer[]>("/customers", { params });
    },

    getCustomer: (id: number) => {
        return axiosClient.get<Customer>(`/customers/${id}`);
    },

    createCustomer: (customer: Omit<Customer, 'id'>) => {
        return axiosClient.post<Customer>("/customers", customer);
    },

    updateCustomer: (id: number, customer: Omit<Customer, 'id'>) => {
        return axiosClient.put(`/customers/${id}`, customer);
    },

    deleteCustomer: (id: number) => {
        return axiosClient.delete(`/customers/${id}`);
    }
};