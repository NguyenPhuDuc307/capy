import axiosClient from "./axiosClient";

export interface Product {
    id?: number;
    name: string;
    description: string;
    price: number;
    stock: number;
    category: string;
}

export const productsApi = {
    getProducts: (q?: string) => {
        const params = q ? { q } : undefined;
        return axiosClient.get<Product[]>("/products", { params });
    },

    getProduct: (id: number) => {
        return axiosClient.get<Product>(`/products/${id}`);
    },

    createProduct: (product: Omit<Product, 'id'>) => {
        return axiosClient.post<Product>("/products", product);
    },

    updateProduct: (id: number, product: Omit<Product, 'id'>) => {
        return axiosClient.put(`/products/${id}`, product);
    },

    deleteProduct: (id: number) => {
        return axiosClient.delete(`/products/${id}`);
    },

    importProducts: (file: File) => {
        const formData = new FormData();
        formData.append('file', file);
        return axiosClient.post("/products/import", formData, {
            headers: {
                'Content-Type': 'multipart/form-data',
            },
        });
    }
};