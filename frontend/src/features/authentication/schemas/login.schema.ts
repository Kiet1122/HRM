import { z } from 'zod';
export const loginSchema=z.object({actor:z.enum(['employee','manager','hr','director','admin']),employeeCode:z.string().trim().min(3,'Nhập ít nhất 3 ký tự')});
export type LoginInput=z.infer<typeof loginSchema>;
