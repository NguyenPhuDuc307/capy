import React, { useState, useEffect } from 'react';
import { productsApi, type Product } from '../api/productsApi';
import { useNavigate } from 'react-router-dom';
import { useAuthStore } from '../store/authStore';

const Products: React.FC = () => {
    const [products, setProducts] = useState<Product[]>([]);
    const [loading, setLoading] = useState(false);
    const navigate = useNavigate();
    const [error, setError] = useState<string>('');
    const [searchQuery, setSearchQuery] = useState('');
    const [showForm, setShowForm] = useState(false);
    const { token } = useAuthStore();
    const [editingProduct, setEditingProduct] = useState<Product | null>(null);
    const [formData, setFormData] = useState({
        name: '',
        description: '',
        price: 0,
        stock: 0,
        category: ''
    });

    useEffect(() => {
        if (!token) {
            navigate('/login');
            return;
        }

        loadProducts();
    }, [navigate, token]);

    const loadProducts = async (q?: string) => {
        setLoading(true);
        setError('');
        try {
            const response = await productsApi.getProducts(q);
            setProducts(response.data);
        } catch {
            setError('Không thể tải danh sách sản phẩm');
        } finally {
            setLoading(false);
        }
    };

    const handleSearch = (e: React.FormEvent) => {
        e.preventDefault();
        loadProducts(searchQuery);
    };

    const handleSubmit = async (e: React.FormEvent) => {
        e.preventDefault();
        setLoading(true);
        try {
            if (editingProduct) {
                await productsApi.updateProduct(editingProduct.id!, formData);
            } else {
                await productsApi.createProduct(formData);
            }
            setShowForm(false);
            setEditingProduct(null);
            setFormData({ name: '', description: '', price: 0, stock: 0, category: '' });
            loadProducts();
        } catch {
            setError(editingProduct ? 'Không thể cập nhật sản phẩm' : 'Không thể tạo sản phẩm');
        } finally {
            setLoading(false);
        }
    };

    const handleEdit = (product: Product) => {
        setEditingProduct(product);
        setFormData({
            name: product.name,
            description: product.description,
            price: product.price,
            stock: product.stock,
            category: product.category
        });
        setShowForm(true);
    };

    const handleDelete = async (id: number) => {
        if (!confirm('Bạn có chắc muốn xóa sản phẩm này?')) return;
        
        setLoading(true);
        try {
            await productsApi.deleteProduct(id);
            loadProducts();
        } catch {
            setError('Không thể xóa sản phẩm');
        } finally {
            setLoading(false);
        }
    };

    const handleImport = async (e: React.ChangeEvent<HTMLInputElement>) => {
        const file = e.target.files?.[0];
        if (!file) return;

        setLoading(true);
        try {
            await productsApi.importProducts(file);
            loadProducts();
            e.target.value = '';
        } catch {
            setError('Không thể import sản phẩm');
        } finally {
            setLoading(false);
        }
    };

    if (!token) {
        return null; // Will redirect in useEffect
    }

    return (
        <div className="container-fluid p-4">
            <h1 className="mb-4">Quản lý Sản phẩm</h1>
            
            {error && (
                <div className="alert alert-danger">
                    {error}
                </div>
            )}

            <div className="mb-4">
                <form onSubmit={handleSearch} className="d-flex gap-2 mb-3">
                    <input
                        type="text"
                        placeholder="Tìm kiếm sản phẩm..."
                        value={searchQuery}
                        onChange={(e) => setSearchQuery(e.target.value)}
                        className="form-control"
                    />
                    <button type="submit" className="btn btn-primary text-nowrap">Tìm kiếm</button>
                </form>
                
                <div className="d-flex gap-2">
                    <button 
                        onClick={() => {
                            setShowForm(true);
                            setEditingProduct(null);
                            setFormData({ name: '', description: '', price: 0, stock: 0, category: '' });
                        }}
                        className="btn btn-success"
                    >
                        Thêm sản phẩm
                    </button>
                    
                    <label className="btn btn-info">
                        Import CSV
                        <input type="file" accept=".csv" onChange={handleImport} className="d-none" />
                    </label>
                </div>
            </div>

            {showForm && (
                <div className="card mb-4">
                    <div className="card-body">
                        <h3 className="card-title">{editingProduct ? 'Sửa sản phẩm' : 'Thêm sản phẩm mới'}</h3>
                        <form onSubmit={handleSubmit}>
                            <div className="mb-3">
                                <label className="form-label">Tên sản phẩm:</label>
                                <input
                                    type="text"
                                    required
                                    value={formData.name}
                                    onChange={(e) => setFormData({ ...formData, name: e.target.value })}
                                    className="form-control"
                                />
                            </div>

                            <div className="mb-3">
                                <label className="form-label">Mô tả:</label>
                                <textarea
                                    value={formData.description}
                                    onChange={(e) => setFormData({ ...formData, description: e.target.value })}
                                    className="form-control"
                                    rows={3}
                                />
                            </div>

                            <div className="row mb-3">
                                <div className="col-md-6">
                                    <label className="form-label">Giá:</label>
                                    <input
                                        type="number"
                                        required
                                        min="0"
                                        step="0.01"
                                        value={formData.price}
                                        onChange={(e) => setFormData({ ...formData, price: parseFloat(e.target.value) || 0 })}
                                        className="form-control"
                                    />
                                </div>
                                
                                <div className="col-md-6">
                                    <label className="form-label">Tồn kho:</label>
                                    <input
                                        type="number"
                                        required
                                        min="0"
                                        value={formData.stock}
                                        onChange={(e) => setFormData({ ...formData, stock: parseInt(e.target.value) || 0 })}
                                        className="form-control"
                                    />
                                </div>
                            </div>

                            <div className="mb-3">
                                <label className="form-label">Danh mục:</label>
                                <input
                                    type="text"
                                    required
                                    value={formData.category}
                                    onChange={(e) => setFormData({ ...formData, category: e.target.value })}
                                    className="form-control"
                                />
                            </div>

                            <div className="d-flex gap-2">
                                <button 
                                    type="submit" 
                                    disabled={loading}
                                    className="btn btn-success"
                                >
                                    {loading ? 'Đang xử lý...' : (editingProduct ? 'Cập nhật' : 'Thêm')}
                                </button>
                                
                                <button 
                                    type="button" 
                                    onClick={() => {
                                        setShowForm(false);
                                        setEditingProduct(null);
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
                            <th>Mô tả</th>
                            <th>Giá</th>
                            <th>Tồn kho</th>
                            <th>Danh mục</th>
                            <th>Action</th>
                        </tr>
                    </thead>
                    <tbody>
                        {products.map((product) => (
                            <tr key={product.id}>
                                <td>{product.id}</td>
                                <td>{product.name}</td>
                                <td>{product.description}</td>
                                <td>{product.price.toLocaleString()} VND</td>
                                <td>{product.stock}</td>
                                <td>{product.category}</td>
                                <td>
                                    <div className="d-flex gap-1">
                                        <button
                                            onClick={() => handleEdit(product)}
                                            className="btn btn-warning btn-sm"
                                        >
                                            Sửa
                                        </button>
                                        <button
                                            onClick={() => handleDelete(product.id!)}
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

            {products.length === 0 && !loading && (
                <div className="text-center text-muted p-4">
                    Không có sản phẩm nào
                </div>
            )}
        </div>
    );
};

export default Products;