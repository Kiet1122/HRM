import type { ChangeEvent, FormEvent } from 'react';
import { CalendarDays } from 'lucide-react';

interface MonthPickerProps {
  id: string;
  value: string;
  onValueChange: (value: string) => void;
  ariaLabel?: string;
  disabled?: boolean;
  className?: string;
}

const formatMonthVi = (value: string) => {
  const match = /^(\d{4})-(\d{2})$/.exec(value);
  return match ? `Tháng ${match[2]}/${match[1]}` : 'Chọn tháng';
};

export function MonthPicker({
  id,
  value,
  onValueChange,
  ariaLabel = 'Tháng công',
  disabled = false,
  className = '',
}: MonthPickerProps) {
  const handleChange = (event: ChangeEvent<HTMLInputElement> | FormEvent<HTMLInputElement>) => {
    if (event.currentTarget.value) onValueChange(event.currentTarget.value);
  };

  return (
    <div className={`relative h-11 min-w-[170px] ${className}`}>
      <div
        aria-hidden="true"
        className="flex h-full items-center justify-between rounded-xl border border-slate-300 bg-white px-3 text-sm font-medium text-slate-900 shadow-sm"
      >
        <span>{formatMonthVi(value)}</span>
        <CalendarDays className="h-4 w-4 text-slate-700" />
      </div>
      <input
        id={id}
        type="month"
        value={value}
        aria-label={ariaLabel}
        disabled={disabled}
        onInput={handleChange}
        onChange={handleChange}
        className="absolute inset-0 h-full w-full cursor-pointer opacity-0 disabled:cursor-not-allowed"
      />
    </div>
  );
}
