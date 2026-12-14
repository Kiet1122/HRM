import { render, screen } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { describe, expect, it } from 'vitest';
import { NotFoundState, PermissionDeniedState, UnavailableState } from './FeedbackStates';

describe('public system states', () => {
  it.each([
    [<PermissionDeniedState key="denied"/>, 'Không có quyền truy cập'],
    [<UnavailableState key="unavailable"/>, 'Nội dung không khả dụng'],
    [<NotFoundState key="missing"/>, 'Đường dẫn không tồn tại'],
  ])('renders a controlled Vietnamese state', (state, heading) => {
    render(<MemoryRouter>{state}</MemoryRouter>);
    expect(screen.getByRole('heading', { name: heading })).toBeInTheDocument();
  });
});
