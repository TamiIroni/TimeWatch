import { useState } from 'react';

interface Props {
  employeeName: string;
  onConfirm: (reason: string) => Promise<void>;
  onCancel: () => void;
}

export function ForceCloseModal({ employeeName, onConfirm, onCancel }: Props) {
  const [reason, setReason] = useState('');
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState('');

  async function handleConfirm() {
    if (!reason.trim()) {
      setError('Please provide a reason.');
      return;
    }
    setLoading(true);
    try {
      await onConfirm(reason);
    } catch {
      setError('Failed to force-close shift.');
    } finally {
      setLoading(false);
    }
  }

  return (
    <div className="modal-overlay">
      <div className="modal">
        <h3>Force Close Shift</h3>
        <p>Close open shift for <strong>{employeeName}</strong>?</p>
        <textarea
          className="textarea"
          placeholder="Reason (required)"
          value={reason}
          onChange={(e) => setReason(e.target.value)}
          rows={3}
        />
        {error && <p className="error-text">{error}</p>}
        <div className="modal__actions">
          <button className="btn btn--secondary" onClick={onCancel} disabled={loading}>
            Cancel
          </button>
          <button className="btn btn--danger" onClick={handleConfirm} disabled={loading}>
            {loading ? 'Closing...' : 'Force Close'}
          </button>
        </div>
      </div>
    </div>
  );
}
