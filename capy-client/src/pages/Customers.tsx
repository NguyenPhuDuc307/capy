import React, { useState, useEffect } from 'react';
import { customersApi, type Customer } from '../api/customersApi';
import { useNavigate } from 'react-router-dom';
import { useAuthStore } from '../store/authStore';

const Customers: React.FC = () => {
    const [customers, setCustomers] = useState<Customer[]>([]);
    const [loading, setLoading] = useState(false);
    const [error, setError] = useState<string>('');
    const navigate = useNavigate();
    const { token } = useAuthStore();
    const [searchQuery, setSearchQuery] = useState('');
    const [showForm, setShowForm] = useState(false);
    const [editingCustomer, setEditingCustomer] = useState<Customer | null>(null);
    const [formData, setFormData] = useState({
        name: '',
        email: '',
        phone: '',
        address: ''
    });

    useEffect(() => {
        if (!token) {
            navigate('/login');
            return;
        }

        loadCustomers();
    }, [navigate, token]);

    const loadCustomers = async (q?: string) => {
        setLoading(true);
        setError('');
        try {
            const response = await customersApi.getCustomers(q);
            setCustomers(response.data);
        } catch {
            setError('Không thể tải danh sách khách hàng');
        } finally {
            setLoading(false);
        }
    };

    const handleSearch = (e: React.FormEvent) => {
        e.preventDefault();
        loadCustomers(searchQuery);
    };

    const handleSubmit = async (e: React.FormEvent) => {
        e.preventDefault();
        setLoading(true);
        try {
            if (editingCustomer) {
                await customersApi.updateCustomer(editingCustomer.id!, formData);
            } else {
                await customersApi.createCustomer(formData);
            }
            setShowForm(false);
            setEditingCustomer(null);
            setFormData({ name: '', email: '', phone: '', address: '' });
            loadCustomers();
        } catch {
            setError(editingCustomer ? 'Không thể cập nhật khách hàng' : 'Không thể tạo khách hàng');
        } finally {
            setLoading(false);
        }
    };

    const handleEdit = (customer: Customer) => {
        setEditingCustomer(customer);
        setFormData({
            name: customer.name,
            email: customer.email,
            phone: customer.phone,
            address: customer.address
        });
        setShowForm(true);
    };

    const handleDelete = async (id: number) => {
        if (!confirm('Bạn có chắc muốn xóa khách hàng này?')) return;

        setLoading(true);
        try {
            await customersApi.deleteCustomer(id);
            loadCustomers();
        } catch {
            setError('Không thể xóa khách hàng');
        } finally {
            setLoading(false);
        }
    };

    if (!token) {
        return null;
    }

    return (
        <div className="container-fluid p-4">
            <h1 className="mb-4">Quản lý Khách hàng</h1>

            {error && (
                <div className="alert alert-danger">
                    {error}
                </div>
            )}

            <div className="mb-4">
                <form onSubmit={handleSearch} className="d-flex gap-2 mb-3">
                    <input
                        type="text"
                        placeholder="Tìm kiếm khách hàng..."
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
                        setEditingCustomer(null);
                        setFormData({ name: '', email: '', phone: '', address: '' });
                    }}
                    className="btn btn-success"
                >
                    Thêm khách hàng
                </button>
            </div>

            {showForm && (
                <div className="card mb-4">
                    <div className="card-body">
                        <h3 className="card-title">{editingCustomer ? 'Sửa khách hàng' : 'Thêm khách hàng mới'}</h3>
                        <form onSubmit={handleSubmit}>
                            <div className="mb-3">
                                <label className="form-label">Tên khách hàng:</label>
                                <input
                                    type="text"
                                    required
                                    value={formData.name}
                                    onChange={(e) => setFormData({ ...formData, name: e.target.value })}
                                    className="form-control"
                                />
                            </div>

                            <div className="mb-3">
                                <label className="form-label">Email:</label>
                                <input
                                    type="email"
                                    required
                                    value={formData.email}
                                    onChange={(e) => setFormData({ ...formData, email: e.target.value })}
                                    className="form-control"
                                />
                            </div>

                            <div className="mb-3">
                                <label className="form-label">Số điện thoại:</label>
                                <input
                                    type="tel"
                                    required
                                    value={formData.phone}
                                    onChange={(e) => setFormData({ ...formData, phone: e.target.value })}
                                    className="form-control"
                                />
                            </div>

                            <div className="mb-3">
                                <label className="form-label">Địa chỉ:</label>
                                <textarea
                                    required
                                    value={formData.address}
                                    onChange={(e) => setFormData({ ...formData, address: e.target.value })}
                                    className="form-control"
                                    rows={3}
                                />
                            </div>

                            <div className="d-flex gap-2">
                                <button
                                    type="submit"
                                    disabled={loading}
                                    className="btn btn-success"
                                >
                                    {loading ? 'Đang xử lý...' : (editingCustomer ? 'Cập nhật' : 'Thêm')}
                                </button>

                                <button
                                    type="button"
                                    onClick={() => {
                                        setShowForm(false);
                                        setEditingCustomer(null);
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
                            <th>Tên</th>
                            <th>Email</th>
                            <th>Số điện thoại</th>
                            <th>Địa chỉ</th>
                            <th>Action</th>
                        </tr>
                    </thead>
                    <tbody>
                        {customers.map((customer) => (
                            <tr key={customer.id}>
                                <td>{customer.id}</td>
                                <td>{customer.name}</td>
                                <td>{customer.email}</td>
                                <td>{customer.phone}</td>
                                <td>{customer.address}</td>
                                <td>
                                    <div className="d-flex gap-1">
                                        <button
                                            onClick={() => handleEdit(customer)}
                                            className="btn btn-warning btn-sm"
                                        >
                                            Sửa
                                        </button>
                                        <button
                                            onClick={() => handleDelete(customer.id!)}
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

            {customers.length === 0 && !loading && (
                <div className="text-center text-muted p-4">
                    Không có khách hàng nào
                </div>
            )}
        </div>
    );
};

export default Customers;