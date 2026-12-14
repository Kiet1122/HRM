export type DataMode = 'api';

const browserHost = typeof window !== 'undefined' ? window.location.hostname : '';
const isLanHrHost = browserHost === '192.168.1.100' || browserHost === 'hrm.local';

export const apiConfig = {
  // LAN pages are served by Hrm.Api itself. Keep them on the real API even
  // when a stale/missing Vite env file was used to build the static bundle.
  // Local development must exercise the real backend. Mock mode is explicit.
  dataMode: 'api' as DataMode,
  // Same-origin requests go through Vite's HTTP proxy during LAN development.
  baseUrl: (import.meta.env.VITE_HRM_API_URL ?? (import.meta.env.DEV || isLanHrHost ? '/api/hrm/v1' : 'http://localhost:7187/api/hrm/v1')).replace(/\/$/, ''),
  // The Development backend enables DemoHeader authentication. Enable the
  // matching headers by default for local Vite runs; real OIDC remains opt-in.
  demoHeaderAuthentication: false,
  officeLocation: import.meta.env.VITE_OFFICE_LATITUDE && import.meta.env.VITE_OFFICE_LONGITUDE
    ? {
        latitude:Number(import.meta.env.VITE_OFFICE_LATITUDE),
        longitude:Number(import.meta.env.VITE_OFFICE_LONGITUDE),
        radiusMeters:Number(import.meta.env.VITE_OFFICE_RADIUS_METERS ?? 100),
      }
    : null,
};

export const isApiMode = apiConfig.dataMode === 'api';
