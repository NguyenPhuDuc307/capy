import React, { useState, useEffect } from 'react';
import { ordersApi, type Order } from '../api/ordersApi';
import { customersApi, type Customer } from '../api/customersApi';

const Orders: React.FC = () => {
    const [orders, setOrders] = useState<Order[]>([]);
    const [customers, setCustomers] = useState<Customer[]>([]);
    const [loading, setLoading] = useState(false);
    const [error, setError] = useState<string>('');
    const [showForm, setShowForm] = useState(false);
    const [editingOrder, setEditingOrder] = useState<Order | null>(null);
    const [formData, setFormData] = useState({
        orderCode: '',
        customerId: 0,
        invoiceFileUrl: '',
        status: 'Pending'
    });

    useEffect(() => {
        loadOrders();
        loadCustomers();
    }, []);

    const loadOrders = async () => {
        setLoading(true);
        setError('');
        try {
            const response = await ordersApi.getOrders();
            setOrders(response.data);
        } catch {
            setError('Không thể tải danh sách đơn hàng');
        } finally {
            setLoading(false);
        }
    };

    const loadCustomers = async () => {
        try {
            const response = await customersApi.getCustomers();
            setCustomers(response.data);
        } catch {
            setError('Không thể tải danh sách khách hàng');
        }
    };

    const handleSubmit = async (e: React.FormEvent) => {
        e.preventDefault();
        if (formData.customerId === 0) {
            setError('Vui lòng chọn khách hàng');
            return;
        }
        
        setLoading(true);
        try {
            if (editingOrder) {
                await ordersApi.updateOrder(editingOrder.id!, formData);
            } else {
                await ordersApi.createOrder(formData);
            }
            setShowForm(false);
            setEditingOrder(null);
            setFormData({ orderCode: '', customerId: 0, invoiceFileUrl: '', status: 'Pending' });
            loadOrders();
        } catch {
            setError(editingOrder ? 'Không thể cập nhật đơn hàng' : 'Không thể tạo đơn hàng');
        } finally {
            setLoading(false);
        }
    };

    const handleEdit = (order: Order) => {
        setEditingOrder(order);
        setFormData({
            orderCode: order.orderCode,
            customerId: order.customerId,
            invoiceFileUrl: order.invoiceFileUrl || '',
            status: order.status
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

    return (
        <div className="container-fluid p-4">
            <h1 className="mb-4">Quản lý Đơn hàng</h1>
            
            {error && (
                <div className="alert alert-danger">
                    {error}
                </div>
            )}

            <div className="mb-4">
                <button 
                    onClick={() => {
                        setShowForm(true);
                        setEditingOrder(null);
                        setFormData({ orderCode: '', customerId: 0, invoiceFileUrl: '', status: 'Pending' });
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
                            <div className="mb-3">
                                <label className="form-label">Mã đơn hàng:</label>
                                <input
                                    type="text"
                                    required
                                    value={formData.orderCode}
                                    onChange={(e) => setFormData({ ...formData, orderCode: e.target.value })}
                                    className="form-control"
                                />
                            </div>

                            <div className="mb-3">
                                <label className="form-label">Khách hàng:</label>
                                <select
                                    required
                                    value={formData.customerId}
                                    onChange={(e) => setFormData({ ...formData, customerId: parseInt(e.target.value) })}
                                    className="form-select"
                                >
                                    <option value={0}>Chọn khách hàng</option>
                                    {customers.map((customer) => (
                                        <option key={customer.id} value={customer.id}>
                                            {customer.name} - {customer.email}
                                        </option>
                                    ))}
                                </select>
                            </div>

                            <div className="mb-3">
                                <label className="form-label">URL file hóa đơn:</label>
                                <input
                                    type="url"
                                    value={formData.invoiceFileUrl}
                                    onChange={(e) => setFormData({ ...formData, invoiceFileUrl: e.target.value })}
                                    className="form-control"
                                />
                            </div>

                            <div className="mb-3">
                                <label className="form-label">Trạng thái:</label>
                                <select
                                    required
                                    value={formData.status}
                                    onChange={(e) => setFormData({ ...formData, status: e.target.value })}
                                    className="form-select"
                                >
                                    <option value="Pending">Chờ xử lý</option>
                                    <option value="Processing">Đang xử lý</option>
                                    <option value="Completed">Hoàn thành</option>
                                    <option value="Cancelled">Đã hủy</option>
                                </select>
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
                <table className="table table-striped table-bordered">
                    <thead className="table-dark">
                        <tr>
                            <th>ID</th>
                            <th>Mã đơn hàng</th>
                            <th>Khách hàng</th>
                            <th>Email</th>
                            <th>Trạng thái</th>
                            <th>Hóa đơn</th>
                            <th>Thao tác</th>
                        </tr>
                    </thead>
                    <tbody>
                        {orders.map((order) => (
                            <tr key={order.id}>
                                <td>{order.id}</td>
                                <td>{order.orderCode}</td>
                                <td>{order.customer?.name}</td>
                                <td>{order.customer?.email}</td>
                                <td>
                                    <span className={`badge ${
                                        order.status === 'Completed' ? 'bg-success' :
                                        order.status === 'Processing' ? 'bg-warning' :
                                        order.status === 'Cancelled' ? 'bg-danger' :
                                        'bg-secondary'
                                    }`}>
                                        {order.status === 'Pending' ? 'Chờ xử lý' :
                                         order.status === 'Processing' ? 'Đang xử lý' :
                                         order.status === 'Completed' ? 'Hoàn thành' :
                                         order.status === 'Cancelled' ? 'Đã hủy' : order.status}
                                    </span>
                                </td>
                                <td>
                                    {order.invoiceFileUrl ? (
                                        <a href={order.invoiceFileUrl} target="_blank" rel="noopener noreferrer" className="btn btn-link btn-sm">
                                            Xem hóa đơn
                                        </a>
                                    ) : (
                                        <span className="text-muted">Chưa có</span>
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
                                            onClick={() => handleDelete(order.id!)}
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