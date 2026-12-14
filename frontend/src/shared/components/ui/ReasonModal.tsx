import { X } from 'lucide-react';

interface ReasonModalProps {
  open: boolean;
  title: string;
  description: string;
  confirmLabel: string;
  value: string;
  placeholder?: string;
  busy?: boolean;
  onChange: (value: string) => void;
  onCancel: () => void;
  onConfirm: () => void;
}

export function ReasonModal({
  open,
  title,
  description,
  confirmLabel,
  value,
  placeholder = 'Nhập lý do để lưu vào lịch sử...',
  busy = false,
  onChange,
  onCancel,
  onConfirm,
}: ReasonModalProps) {
  if (!open) return null;

  return (
    <div
      className="modal-backdrop"
      role="presentation"
      onClick={(event) => {
        if (event.target === event.currentTarget) onCancel();
      }}
    >
      <div className="modal" role="dialog" aria-modal="true" aria-labelledby="reason-modal-title">
        <div className="modal-head">
          <div>
            <span className="eyebrow">AUDIT REQUIRED</span>
            <h2 id="reason-modal-title">{title}</h2>
          </div>
          <button className="icon-btn" aria-label="Đóng" onClick={onCancel} type="button">
            <X />
          </button>
        </div>
        <p className="text-sm text-slate-500">{description}</p>
        <label className="field">
          Lý do <span className="text-rose-600">*</span>
          <textarea
            rows={4}
            autoFocus
            value={value}
            placeholder={placeholder}
            onChange={(event) => onChange(event.target.value)}
          />
        </label>
        <div className="modal-actions">
          <button className="btn secondary" type="button" onClick={onCancel} disabled={busy}>Hủy</button>
          <button className="btn primary" type="button" onClick={onConfirm} disabled={busy || !value.trim()}>
            {busy ? 'Đang xử lý...' : confirmLabel}
          </button>
        </div>
      </div>
    </div>
  );
}
