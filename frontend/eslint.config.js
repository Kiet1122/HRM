import jsxA11y from 'eslint-plugin-jsx-a11y';
export default [{files:['src/**/*.{ts,tsx}'],plugins:{'jsx-a11y':jsxA11y},rules:{...jsxA11y.flatConfigs.recommended.rules}}];
