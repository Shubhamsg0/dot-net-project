import React, { useState } from 'react';
import { Row, Col, Card, Form, Button } from 'react-bootstrap';

const ReviewsSection = ({ vendor }) => {
    // Mock reviews for now, till backend supports it
    const initialReviews = [
        { id: 1, user: "Rahul S.", rating: 5, comment: "Absolutely amazing photos!", date: "2 days ago" },
        { id: 2, user: "Priya M.", rating: 4, comment: "Great work, but slightly delayed delivery.", date: "1 week ago" }
    ];

    const [reviews, setReviews] = useState(initialReviews);
    const [newReview, setNewReview] = useState({ rating: 5, comment: '' });

    const handleReviewSubmit = (e) => {
        e.preventDefault();

        if (!newReview.comment.trim()) { alert("Review cannot be empty"); return; }
        if (/[^a-zA-Z0-9\s.,!?'"-]/.test(newReview.comment)) { alert("Review contains invalid characters"); return; }

        const review = {
            id: Date.now(),
            user: "You",
            rating: parseInt(newReview.rating),
            comment: newReview.comment,
            date: "Just now"
        };
        setReviews([review, ...reviews]);
        setNewReview({ rating: 5, comment: '' });
    };

    return (
        <Row>
            <Col md={7}>
                <h5 className="fw-bold mb-3">Customer Reviews</h5>
                {reviews.map(review => (
                    <Card key={review.id} className="mb-3 border-0 shadow-sm">
                        <Card.Body>
                            <div className="d-flex justify-content-between">
                                <h6 className="fw-bold mb-1">{review.user}</h6>
                                <span className="text-warning">{'★'.repeat(review.rating)}</span>
                            </div>
                            <small className="text-muted d-block mb-2">{review.date}</small>
                            <p className="mb-0 text-secondary">"{review.comment}"</p>
                        </Card.Body>
                    </Card>
                ))}
            </Col>
            <Col md={5}>
                <Card className="border-0 shadow-sm">
                    <Card.Body>
                        <h5 className="fw-bold mb-3">Leave a Review</h5>
                        <Form onSubmit={handleReviewSubmit}>
                            <Form.Group className="mb-3">
                                <Form.Label>Rating</Form.Label>
                                <Form.Select
                                    value={newReview.rating}
                                    onChange={(e) => setNewReview({ ...newReview, rating: e.target.value })}
                                >
                                    <option value="5">5 - Excellent</option>
                                    <option value="4">4 - Very Good</option>
                                    <option value="3">3 - Good</option>
                                    <option value="2">2 - Fair</option>
                                    <option value="1">1 - Poor</option>
                                </Form.Select>
                            </Form.Group>
                            <Form.Group className="mb-3">
                                <Form.Label>Comment</Form.Label>
                                <Form.Control
                                    as="textarea"
                                    rows={3}
                                    placeholder="Share your experience..."
                                    value={newReview.comment}
                                    onChange={(e) => setNewReview({ ...newReview, comment: e.target.value })}
                                />
                            </Form.Group>
                            <Button type="submit" variant="primary" className="w-100">Submit Review</Button>
                        </Form>
                    </Card.Body>
                </Card>
            </Col>
        </Row>
    );
};

export default ReviewsSection;
