import React, { useState, useEffect } from 'react';
import { ordersApi, type Order, type OrderCreateRequest, type OrderUpdateRequest } from '../api/ordersApi';
import { customersApi, type Customer } from '../api/customersApi';
import { productsApi, type Product } from '../api/productsApi';
import { useNavigate } from 'react-router-dom';
import { useAuthStore } from '../store/authStore';

const Orders: React.FC = () => {
    const [orders, setOrders] = useState<Order[]>([]);
    const [customers, setCustomers] = useState<Customer[]>([]);
    const [products, setProducts] = useState<Product[]>([]);
    const [loading, setLoading] = useState(false);
    const [error, setError] = useState<string>('');
    const navigate = useNavigate();
    const { token } = useAuthStore();
    const [searchQuery, setSearchQuery] = useState('');
    const [showForm, setShowForm] = useState(false);
    const [editingOrder, setEditingOrder] = useState<Order | null>(null);
    const [formData, setFormData] = useState({
        orderCode: '',
        customerId: 0,
        status: 'Pending',
        productIds: [] as number[],
        invoiceFile: null as File | null
    });

    useEffect(() => {
        if (!token) {
            navigate('/login');
            return;
        }
        const initData = async () => {
            try {
                const [ordersRes, customersRes, productsRes] = await Promise.all([
                    ordersApi.getOrders(),
                    customersApi.getCustomers(),
                    productsApi.getProducts()
                ]);
                setOrders(ordersRes.data);
                setCustomers(customersRes.data);
                setProducts(productsRes.data);
            } catch {
                setError('Không thể tải dữ liệu');
            }
        };
        initData();
    }, [navigate, token]);

    const loadOrders = async (q?: string) => {
        setLoading(true);
        setError('');
        try {
            const params = q ? { q: q } : undefined;
            const response = await ordersApi.getOrders(params);
            setOrders(response.data);
        } catch {
            setError('Không thể tải danh sách đơn hàng');
        } finally {
            setLoading(false);
        }
    };

    const handleSearch = (e: React.FormEvent) => {
        e.preventDefault();
        loadOrders(searchQuery);
    };

    const handleSubmit = async (e: React.FormEvent) => {
        e.preventDefault();
        setLoading(true);
        try {
            if (editingOrder) {
                const updateData: OrderUpdateRequest = {
                    orderCode: formData.orderCode,
                    customerId: formData.customerId,
                    status: formData.status,
                    productIds: formData.productIds,
                    invoiceFile: formData.invoiceFile || undefined
                };
                await ordersApi.updateOrder(editingOrder.id, updateData);
            } else {
                const createData: OrderCreateRequest = {
                    orderCode: formData.orderCode,
                    customerId: formData.customerId,
                    productIds: formData.productIds,
                    invoiceFile: formData.invoiceFile || undefined
                };
                await ordersApi.createOrder(createData);
            }
            setShowForm(false);
            setEditingOrder(null);
            resetForm();
            loadOrders();
        } catch {
            setError(editingOrder ? 'Không thể cập nhật đơn hàng' : 'Không thể tạo đơn hàng');
        } finally {
            setLoading(false);
        }
    };

    const resetForm = () => {
        setFormData({
            orderCode: '',
            customerId: 0,
            status: 'Pending',
            productIds: [],
            invoiceFile: null
        });
    };

    const handleEdit = (order: Order) => {
        setEditingOrder(order);
        setFormData({
            orderCode: order.orderCode || '',
            customerId: order.customerId,
            status: order.status || 'Pending',
            productIds: order.orderDetails?.map(od => od.productId) || [],
            invoiceFile: null
        });
        setShowForm(true);
    };

    const handleDelete = async (id: number) => {
        if (!confirm('Bạn có chắc muốn xóa đơn hàng này?')) return;
        
        setLoading(true);
        try {
            await ordersApi.deleteOrder(id);
            loadOrders();
        } catch {
            setError('Không thể xóa đơn hàng');
        } finally {
            setLoading(false);
        }
    };

    const handleDownloadInvoice = async (id: number, orderCode: string) => {
        try {
            const response = await ordersApi.downloadInvoice(id);
            const blob = response.data;
            const url = window.URL.createObjectURL(blob);
            const a = document.createElement('a');
            a.href = url;
            a.download = `invoice-${orderCode}.pdf`;
            document.body.appendChild(a);
            a.click();
            window.URL.revokeObjectURL(url);
            document.body.removeChild(a);
        } catch {
            setError('Failed to download invoice file');
        }
    };

    const handleProductToggle = (productId: number) => {
        setFormData(prev => ({
            ...prev,
            productIds: prev.productIds.includes(productId)
                ? prev.productIds.filter(id => id !== productId)
                : [...prev.productIds, productId]
        }));
    };

    if(token!){
        return null;
    }

    return (
        <div className="container-fluid p-4">
            <h1 className="mb-4">Quản lý Đơn hàng</h1>
            
            {error && (
                <div className="alert alert-danger">
                    {error}
                </div>
            )}

            <div className="mb-4">
                <form onSubmit={handleSearch} className="d-flex gap-2 mb-3">
                    <input
                        type="text"
                        placeholder="Tìm kiếm đơn hàng..."
                        value={searchQuery}
                        onChange={(e) => setSearchQuery(e.target.value)}
                        className="form-control"
                    />
                    <button type="submit" className="btn btn-primary text-nowrap">
                        Tìm kiếm
                    </button>
                </form>
                
                <button 
                    onClick={() => {
                        setShowForm(true);
                        setEditingOrder(null);
                        resetForm();
                    }}
                    className="btn btn-success"
                >
                    Thêm đơn hàng
                </button>
            </div>

            {showForm && (
                <div className="card mb-4">
                    <div className="card-body">
                        <h3 className="card-title">{editingOrder ? 'Sửa đơn hàng' : 'Thêm đơn hàng mới'}</h3>
                        <form onSubmit={handleSubmit}>
                            <div className="row">
                                <div className="col-md-6">
                                    <div className="mb-3">
                                        <label className="form-label">Mã đơn hàng:</label>
                                        <input
                                            type="text"
                                            required
                                            value={formData.orderCode}
                                            onChange={(e) => setFormData({ ...formData, orderCode: e.target.value })}
                                            className="form-control"
                                            placeholder="Nhập mã đơn hàng"
                                        />
                                    </div>

                                    <div className="mb-3">
                                        <label className="form-label">Khách hàng:</label>
                                        <select
                                            required
                                            value={formData.customerId}
                                            onChange={(e) => setFormData({ ...formData, customerId: Number(e.target.value) })}
                                            className="form-select"
                                        >
                                            <option value="">Chọn khách hàng</option>
                                            {customers.map(customer => (
                                                <option key={customer.id} value={customer.id}>
                                                    {customer.name} - {customer.email}
                                                </option>
                                            ))}
                                        </select>
                                    </div>

                                    {editingOrder && (
                                        <div className="mb-3">
                                            <label className="form-label">Trạng thái:</label>
                                            <select
                                                value={formData.status}
                                                onChange={(e) => setFormData({ ...formData, status: e.target.value })}
                                                className="form-select"
                                            >
                                                <option value="Pending">Pending</option>
                                                <option value="Processing">Processing</option>
                                                <option value="Shipped">Shipped</option>
                                                <option value="Delivered">Delivered</option>
                                                <option value="Cancelled">Cancelled</option>
                                            </select>
                                        </div>
                                    )}

                                    <div className="mb-3">
                                        <label className="form-label">File hóa đơn:</label>
                                        <input
                                            type="file"
                                            onChange={(e) => setFormData({ ...formData, invoiceFile: e.target.files?.[0] || null })}
                                            className="form-control"
                                            accept=".pdf,.jpg,.jpeg,.png"
                                        />
                                    </div>
                                </div>

                                <div className="col-md-6">
                                    <div className="mb-3">
                                        <label className="form-label">Sản phẩm:</label>
                                        <div className="border rounded p-3" style={{ maxHeight: '200px', overflowY: 'auto' }}>
                                            {products.map(product => (
                                                <div key={product.id} className="form-check">
                                                    <input
                                                        className="form-check-input"
                                                        type="checkbox"
                                                        id={`product-${product.id}`}
                                                        checked={formData.productIds.includes(product.id!)}
                                                        onChange={() => handleProductToggle(product.id!)}
                                                    />
                                                    <label className="form-check-label" htmlFor={`product-${product.id}`}>
                                                        {product.name} - {product.price?.toLocaleString('vi-VN')}đ
                                                    </label>
                                                </div>
                                            ))}
                                        </div>
                                    </div>
                                </div>
                            </div>

                            <div className="d-flex gap-2">
                                <button 
                                    type="submit" 
                                    disabled={loading}
                                    className="btn btn-success"
                                >
                                    {loading ? 'Đang xử lý...' : (editingOrder ? 'Cập nhật' : 'Thêm')}
                                </button>
                                
                                <button 
                                    type="button" 
                                    onClick={() => {
                                        setShowForm(false);
                                        setEditingOrder(null);
                                    }}
                                    className="btn btn-secondary"
                                >
                                    Hủy
                                </button>
                            </div>
                        </form>
                    </div>
                </div>
            )}

            {loading && <div className="text-center">Đang tải...</div>}

            <div className="table-responsive">
                <table className="table">
                    <thead>
                        <tr>
                            <th>ID</th>
                            <th>Mã đơn</th>
                            <th>Khách hàng</th>
                            <th>Trạng thái</th>
                            <th>Sản phẩm</th>
                            <th>Hóa đơn</th>
                            <th>Action</th>
                        </tr>
                    </thead>
                    <tbody>
                        {orders.map((order) => (
                            <tr key={order.id}>
                                <td>{order.id}</td>
                                <td>{order.orderCode}</td>
                                <td>
                                    {order.customerName}
                                </td>
                                <td>
                                    {order.status}
                                </td>
                                <td>
                                    {order.orderDetails?.map(detail => (
                                        <div key={detail.id} className="small">
                                            {detail.productName}
                                        </div>
                                    ))}
                                </td>
                                <td>
                                    {order.invoiceFilePath ? (
                                        <button
                                            onClick={() => handleDownloadInvoice(order.id, order.orderCode || '')}
                                            className="btn btn-info btn-sm"
                                        >
                                            Tải xuống
                                        </button>
                                    ) : (
                                        <span className="text-muted">Không có</span>
                                    )}
                                </td>
                                <td>
                                    <div className="d-flex gap-1">
                                        <button
                                            onClick={() => handleEdit(order)}
                                            className="btn btn-warning btn-sm"
                                        >
                                            Sửa
                                        </button>
                                        <button
                                            onClick={() => handleDelete(order.id)}
                                            className="btn btn-danger btn-sm"
                                        >
                                            Xóa
                                        </button>
                                    </div>
                                </td>
                            </tr>
                        ))}
                    </tbody>
                </table>
            </div>

            {orders.length === 0 && !loading && (
                <div className="text-center text-muted p-4">
                    Không có đơn hàng nào
                </div>
            )}
        </div>
    );
};

export default Orders;