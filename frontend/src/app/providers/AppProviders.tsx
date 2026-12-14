import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { Toaster } from 'sonner';
import type { ReactNode } from 'react';
const client=new QueryClient({defaultOptions:{queries:{retry:1,staleTime:15_000}}});
export function AppProviders({children}:{children:ReactNode}){return <QueryClientProvider client={client}>{children}<Toaster position="top-right" richColors/></QueryClientProvider>;}
