import { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import {
  Building2,
  Lock,
  User,
  Eye,
  EyeOff,
  ArrowRight,
  ShieldCheck,
  Users,
  BarChart3,
  Sparkles,
  ShieldAlert,
  HelpCircle,
  Globe,
  CheckCircle2,
  Smartphone,
  Check,
} from 'lucide-react';
import { preferredWorkspaceForLogin, useSessionStore, workspaceHome, type SessionAccount } from '@/app/store/session.store';

const roleLabels: Record<string, string> = {
  employee: 'Nhân viên',
  manager: 'Quản lý',
  hr: 'Nhân sự',
  director: 'Giám đốc',
  admin: 'Quản trị',
};

const featureHighlights = [
  {
    icon: ShieldCheck,
    title: 'Bảo mật Zero-Trust 256-bit',
    desc: 'Phiên đăng nhập mã hóa JWT đầu cuối & kiểm soát phân quyền 5 cấp.',
    color: 'text-blue-400 bg-blue-500/10 border-blue-500/20',
  },
  {
    icon: Users,
    title: 'Quản trị nhân sự tập trung',
    desc: 'Hồ sơ nhân viên, cây tổ chức, ca làm việc & phê duyệt phép tự động.',
    color: 'text-indigo-400 bg-indigo-500/10 border-indigo-500/20',
  },
  {
    icon: BarChart3,
    title: 'Báo cáo & Phân tích Real-time',
    desc: 'Theo dõi chỉ số chấm công, biến động nhân sự & chi phí lương tự động.',
    color: 'text-purple-400 bg-purple-500/10 border-purple-500/20',
  },
];

export function LoginPage() {
  const [username, setUsername] = useState('');
  const [password, setPassword] = useState('');
  const [showPassword, setShowPassword] = useState(false);
  const [rememberMe, setRememberMe] = useState(true);
  const [error, setError] = useState('');
  const [busy, setBusy] = useState(false);

  const login = useSessionStore((s) => s.login);
  const navigate = useNavigate();

  const submit = async () => {
    setBusy(true);
    setError('');
    try {
      const res = await fetch(`${window.location.origin}/api/auth/login`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ username, password }),
      });
      if (!res.ok) throw new Error('Tên đăng nhập hoặc mật khẩu không chính xác.');
      const data = (await res.json()) as {
        accessToken: string;
        accountId: string;
        name: string;
        employeeCode: string;
        roles: string[];
      };
      const account: SessionAccount = {
        id: data.accountId,
        name: data.name,
        employeeCode: data.employeeCode,
        title: data.roles.map((r) => roleLabels[r] ?? r).join(' + '),
        roles: data.roles as SessionAccount['roles'],
      };
      const mobile = window.matchMedia('(max-width: 767px)').matches;
      const workspace = preferredWorkspaceForLogin(account, mobile);
      login(account, data.accessToken, workspace);
      navigate(workspaceHome(workspace));
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Không thể kết nối máy chủ.');
    } finally {
      setBusy(false);
    }
  };

  return (
    <main className="min-h-screen w-full flex flex-col justify-between bg-[#020617] text-slate-100 font-sans selection:bg-indigo-500 selection:text-white relative overflow-x-hidden p-4 sm:p-6 lg:p-10">
      {/* Soft Ambient Radial Background Lights */}
      <div className="absolute top-[10%] left-[20%] w-[500px] h-[500px] rounded-full bg-indigo-600/15 blur-[150px] pointer-events-none animate-float-slow" />
      <div className="absolute bottom-[10%] right-[20%] w-[500px] h-[500px] rounded-full bg-blue-600/15 blur-[160px] pointer-events-none animate-float-reverse" />
      <div className="absolute top-[40%] right-[40%] w-[400px] h-[400px] rounded-full bg-purple-600/10 blur-[130px] pointer-events-none animate-pulse-glow" />

      {/* Background Cyber Grid */}
      <div
        className="absolute inset-0 opacity-[0.03] pointer-events-none"
        style={{
          backgroundImage: `linear-gradient(rgba(255, 255, 255, 0.1) 1px, transparent 1px), linear-gradient(90deg, rgba(255, 255, 255, 0.1) 1px, transparent 1px)`,
          backgroundSize: '40px 40px',
        }}
      />

      {/* =========================================================================
          TOP NAVBAR - Balanced Header across all screens
         ========================================================================= */}
      <header className="w-full max-w-6xl mx-auto flex items-center justify-between z-20 pb-4">
        <div className="flex items-center gap-3">
          <div className="w-10 h-10 rounded-2xl bg-gradient-to-tr from-indigo-500 via-blue-600 to-indigo-400 p-0.5 shadow-lg shadow-indigo-500/30">
            <div className="w-full h-full bg-[#030712] rounded-[14px] flex items-center justify-center">
              <Building2 className="w-5 h-5 text-indigo-400" />
            </div>
          </div>
          <div>
            <div className="font-extrabold text-xl tracking-tight text-white flex items-center gap-1.5">
              Kinetic <span className="text-transparent bg-clip-text bg-gradient-to-r from-indigo-400 to-cyan-400">HRM</span>
            </div>
            <div className="text-[10px] font-semibold text-slate-400 tracking-widest uppercase">
              Enterprise System
            </div>
          </div>
        </div>

        <div className="flex items-center gap-3">
          <div className="hidden sm:inline-flex items-center gap-2 px-3.5 py-1.5 rounded-full bg-white/5 border border-white/10 backdrop-blur-xl">
            <span className="w-2 h-2 rounded-full bg-emerald-400 animate-pulse" />
            <span className="text-xs font-bold text-slate-300">SSL 256-bit Encryption</span>
          </div>

          <div className="inline-flex items-center gap-1.5 px-3 py-1.5 rounded-full bg-indigo-500/10 border border-indigo-500/20 text-indigo-300 text-xs font-semibold">
            <Globe className="w-3.5 h-3.5" />
            <span>VN</span>
          </div>
        </div>
      </header>

      {/* =========================================================================
          MAIN CENTERED CONTAINER - Perfectly Balanced 2-Column Desktop & Mobile Layout
         ========================================================================= */}
      <div className="w-full max-w-6xl mx-auto my-auto py-6 z-20 grid grid-cols-1 lg:grid-cols-12 gap-8 xl:gap-12 items-center">

        {/* ===== DESKTOP HERO PANEL (Visible on LG screens) ===== */}
        <div className="hidden lg:flex flex-col space-y-6 lg:col-span-7 pr-2">
          <div className="inline-flex items-center gap-2 px-4 py-1.5 rounded-full bg-indigo-500/10 border border-indigo-500/30 text-indigo-300 text-xs font-bold tracking-wider uppercase backdrop-blur-md w-fit">
            <Sparkles className="w-4 h-4 text-indigo-400" />
            Nền Tảng Quản Trị Nhân Sự Doanh Nghiệp
          </div>

          <h1 className="text-4xl xl:text-5xl font-black text-white leading-[1.14] tracking-tight">
            Vận hành nhân sự{' '}
            <span className="text-transparent bg-clip-text bg-gradient-to-r from-blue-400 via-indigo-300 to-purple-400 animate-text-shimmer">
              thông minh & hiện đại
            </span>
            .
          </h1>

          <p className="text-slate-400 text-base leading-relaxed max-w-lg">
            Hệ thống hỗ trợ quản lý toàn diện: Chấm công đa phương thức, Quản lý công phép,
            Sơ đồ tổ chức phân cấp & Bảng lương tự động chính xác.
          </p>

          {/* Feature Highlights Grid */}
          <div className="grid gap-3.5 pt-2">
            {featureHighlights.map((feat) => {
              const Icon = feat.icon;
              return (
                <div
                  key={feat.title}
                  className="p-4 rounded-2xl bg-white/[0.03] border border-white/10 hover:bg-white/[0.06] hover:border-white/20 transition-all duration-300 flex items-start gap-4 group"
                >
                  <div
                    className={`w-10 h-10 rounded-xl border flex items-center justify-center flex-shrink-0 group-hover:scale-105 transition-transform duration-300 ${feat.color}`}
                  >
                    <Icon className="w-5 h-5" />
                  </div>
                  <div className="space-y-0.5">
                    <h4 className="text-sm font-bold text-slate-200 group-hover:text-indigo-300 transition-colors">
                      {feat.title}
                    </h4>
                    <p className="text-xs text-slate-400 leading-relaxed">{feat.desc}</p>
                  </div>
                </div>
              );
            })}
          </div>

          {/* Security Trust Badges */}
          <div className="pt-2 flex items-center gap-6 text-xs text-slate-400">
            <div className="flex items-center gap-2">
              <CheckCircle2 className="w-4 h-4 text-emerald-400" />
              <span>Chống tấn công Brute-Force</span>
            </div>
            <div className="flex items-center gap-2">
              <CheckCircle2 className="w-4 h-4 text-emerald-400" />
              <span>Phân quyền 5 vai trò ISO</span>
            </div>
          </div>
        </div>

        {/* ===== LOGIN FORM CARD (Desktop 5 cols, Mobile 12 cols) ===== */}
        <div className="w-full lg:col-span-5">
          <div className="login-glass-card rounded-3xl p-7 sm:p-9 relative overflow-hidden shadow-2xl">

            {/* Form Header */}
            <div className="mb-7">
              <div className="inline-flex items-center gap-2 px-3 py-1 rounded-full bg-indigo-500/15 border border-indigo-500/30 mb-3">
                <Lock className="w-3.5 h-3.5 text-indigo-400" />
                <span className="text-[11px] font-bold text-indigo-300 uppercase tracking-wider">
                  Hệ Thống Đăng Nhập
                </span>
              </div>

              <h2 className="text-2xl sm:text-3xl font-extrabold text-white tracking-tight">
                Chào mừng trở lại! 👋
              </h2>
              <p className="text-slate-400 text-sm mt-1.5">
                Nhập tên đăng nhập và mật khẩu tài khoản để tiếp tục.
              </p>
            </div>

            {/* Login Form */}
            <form
              onSubmit={(e) => {
                e.preventDefault();
                void submit();
              }}
              className="space-y-4 sm:space-y-5"
            >
              {/* Username Input */}
              <div className="space-y-1.5 sm:space-y-2">
                <label
                  htmlFor="login-username"
                  className="block text-xs font-bold uppercase tracking-wider text-slate-300"
                >
                  Tên đăng nhập
                </label>
                <div className="relative group">
                  <User className="absolute left-4 top-1/2 -translate-y-1/2 w-4 h-4 text-slate-400 group-focus-within:text-indigo-400 transition-colors" />
                  <input
                    id="login-username"
                    type="text"
                    autoComplete="username"
                    value={username}
                    onChange={(e) => setUsername(e.target.value)}
                    required
                    placeholder="Tên đăng nhập tài khoản"
                    className="cyber-input w-full h-12 sm:h-12.5 rounded-2xl pl-11 pr-4 text-white placeholder:text-slate-500 text-sm font-medium"
                  />
                </div>
              </div>

              {/* Password Input */}
              <div className="space-y-1.5 sm:space-y-2">
                <div className="flex items-center justify-between">
                  <label
                    htmlFor="login-password"
                    className="block text-xs font-bold uppercase tracking-wider text-slate-300"
                  >
                    Mật khẩu
                  </label>
                  <button
                    type="button"
                    onClick={() => alert('Vui lòng liên hệ Admin hệ thống để hỗ trợ cấp lại mật khẩu.')}
                    className="text-xs font-semibold text-indigo-400 hover:text-indigo-300 transition-colors cursor-pointer"
                  >
                    Quên mật khẩu?
                  </button>
                </div>

                <div className="relative group">
                  <Lock className="absolute left-4 top-1/2 -translate-y-1/2 w-4 h-4 text-slate-400 group-focus-within:text-indigo-400 transition-colors" />
                  <input
                    id="login-password"
                    type={showPassword ? 'text' : 'password'}
                    autoComplete="current-password"
                    value={password}
                    onChange={(e) => setPassword(e.target.value)}
                    required
                    placeholder="••••••••"
                    className="cyber-input w-full h-12 sm:h-12.5 rounded-2xl pl-11 pr-12 text-white placeholder:text-slate-500 text-sm font-medium"
                  />
                  <button
                    type="button"
                    onClick={() => setShowPassword((v) => !v)}
                    className="absolute right-3.5 top-1/2 -translate-y-1/2 p-1.5 rounded-xl text-slate-400 hover:text-white hover:bg-white/10 transition-colors cursor-pointer"
                    aria-label={showPassword ? 'Ẩn mật khẩu' : 'Hiện mật khẩu'}
                  >
                    {showPassword ? <EyeOff className="w-4 h-4" /> : <Eye className="w-4 h-4" />}
                  </button>
                </div>
              </div>

              {/* Remember Me Checkbox */}
              <div className="flex items-center justify-between pt-1">
                <label className="flex items-center gap-2.5 cursor-pointer group">
                  <input
                    type="checkbox"
                    checked={rememberMe}
                    onChange={(e) => setRememberMe(e.target.checked)}
                    className="w-4 h-4 rounded-md border-white/20 bg-white/5 text-indigo-600 focus:ring-indigo-500 focus:ring-offset-0 cursor-pointer"
                  />
                  <span className="text-xs text-slate-300 group-hover:text-white font-medium">
                    Ghi nhớ đăng nhập
                  </span>
                </label>

                <div className="flex items-center gap-1.5 text-xs text-emerald-400 font-semibold">
                  <Check className="w-3.5 h-3.5" />
                  <span>Bảo mật</span>
                </div>
              </div>

              {/* Error Banner */}
              {error && (
                <div
                  role="alert"
                  className="flex items-center gap-3 p-3.5 rounded-2xl bg-red-500/10 border border-red-500/30 text-red-400 text-xs font-semibold animate-in fade-in duration-200"
                >
                  <ShieldAlert className="w-4.5 h-4.5 flex-shrink-0 text-red-400" />
                  <span>{error}</span>
                </div>
              )}

              {/* Submit Button */}
              <button
                id="login-submit"
                type="submit"
                disabled={busy}
                aria-label="Đăng nhập / Vào không gian"
                className="cyber-glow-btn w-full h-12.5 sm:h-13 rounded-2xl font-black text-sm text-white flex items-center justify-center gap-2.5 cursor-pointer disabled:opacity-50 disabled:cursor-not-allowed mt-2"
              >
                {busy ? (
                  <>
                    <div className="w-4.5 h-4.5 border-2 border-white/30 border-t-white rounded-full animate-spin" />
                    <span>Đang xác thực...</span>
                  </>
                ) : (
                  <>
                    <span>Đăng nhập hệ thống</span>
                    <ArrowRight className="w-4.5 h-4.5" />
                  </>
                )}
              </button>
            </form>

            {/* Mobile Feature Highlights Bar (Visible only on mobile screens < lg) */}
            <div className="lg:hidden mt-6 pt-5 border-t border-white/10 space-y-2">
              <div className="text-[11px] font-bold uppercase tracking-wider text-slate-400 flex items-center gap-1.5">
                <Smartphone className="w-3.5 h-3.5 text-indigo-400" />
                Tính năng hệ thống:
              </div>
              <div className="grid grid-cols-3 gap-2 text-center text-[10px] text-slate-300 font-medium">
                <div className="p-2 rounded-xl bg-white/5 border border-white/10">⚡ Chấm công</div>
                <div className="p-2 rounded-xl bg-white/5 border border-white/10">📋 Duyệt phép</div>
                <div className="p-2 rounded-xl bg-white/5 border border-white/10">💰 Tính lương</div>
              </div>
            </div>

            {/* Bottom Support */}
            <div className="mt-6 pt-4 border-t border-white/10 flex items-center justify-between text-xs text-slate-400">
              <div className="flex items-center gap-1.5">
                <HelpCircle className="w-3.5 h-3.5 text-slate-500" />
                <span>Hỗ trợ:</span>
              </div>
              <a
                href="mailto:support@hrm.local"
                className="text-indigo-400 hover:text-indigo-300 font-semibold transition-colors"
              >
                support@hrm.local
              </a>
            </div>
          </div>
        </div>
      </div>

      {/* =========================================================================
          BOTTOM GLOBAL FOOTER - Balanced & Clean
         ========================================================================= */}
      <footer className="w-full max-w-6xl mx-auto flex flex-col sm:flex-row items-center justify-between gap-3 z-20 pt-4 border-t border-white/10 text-xs text-slate-500">
        <span>© 2026 Kinetic HRM System · Enterprise Edition</span>
        <div className="flex items-center gap-2">
          <ShieldCheck className="w-4 h-4 text-emerald-400" />
          <span>Được bảo vệ bởi Kinetic HRM Guard</span>
        </div>
      </footer>
    </main>
  );
}
