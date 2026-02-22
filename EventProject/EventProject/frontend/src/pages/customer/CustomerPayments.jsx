import React, { useState, useEffect } from 'react';
import { Table, Card, Button, Spinner, Alert } from 'react-bootstrap';
import { useNavigate } from 'react-router-dom';
import api from '../../services/api';

const CustomerPayments = () => {
    const navigate = useNavigate();
    const [payments, setPayments] = useState([]);
    const [loading, setLoading] = useState(true);
    const [error, setError] = useState(null);

    useEffect(() => {
        fetchPayments();
    }, []);

    const fetchPayments = async () => {
        try {
            const response = await api.get('/payment/my-payments');
            setPayments(response.data);
        } catch (err) {
            console.error("Error fetching payments:", err);
            setError("Failed to load payment history.");
        } finally {
            setLoading(false);
        }
    };

    return (
        <div className="animate-fade-in">
            <Button variant="link" className="text-muted ps-0 mb-3 text-decoration-none" onClick={() => navigate(-1)}>
                &larr; Back
            </Button>
            <h2 className="fw-bold mb-4">Payment History</h2>

            {loading ? (
                <div className="text-center py-5">
                    <Spinner animation="border" variant="primary" />
                </div>
            ) : error ? (
                <Alert variant="danger">{error}</Alert>
            ) : (
                <Card className="card-modern border-0">
                    <Table hover responsive className="mb-0 align-middle">
                        <thead className="bg-light">
                            <tr>
                                <th className="ps-4 py-3 border-0">Date</th>
                                <th className="py-3 border-0">Vendor</th>
                                <th className="py-3 border-0">Service</th>
                                <th className="py-3 border-0">Status</th>
                                <th className="py-3 border-0 text-end pe-4">Amount</th>
                            </tr>
                        </thead>
                        <tbody>
                            {payments.length === 0 ? (
                                <tr><td colSpan="5" className="text-center py-4 text-muted">No payment history available</td></tr>
                            ) : (
                                payments.map((p, idx) => (
                                    <tr key={idx}>
                                        <td className="ps-4 font-monospace small">
                                            {new Date(p.timestamp).toLocaleDateString()}
                                        </td>
                                        <td>{p.vendor?.businessName || 'N/A'}</td>
                                        <td>{p.event?.title || 'N/A'}</td>
                                        <td>
                                            <span className="badge bg-success">
                                                {p.status}
                                            </span>
                                        </td>
                                        <td className="text-end pe-4 fw-bold text-success">₹{p.amount.toLocaleString()}</td>
                                    </tr>
                                ))
                            )}
                        </tbody>
                    </Table>
                </Card>
            )}
        </div>
    );
};

export default CustomerPayments;
