/** @type {import('tailwindcss').Config} */
export default {
  content: ['./index.html', './src/**/*.{ts,tsx}'],
  theme: {
    extend: {
      colors: {
        caderno: {
          papel: '#FDF8EC',
          pauta: '#C8DCF0',
          margem: '#E57373',
          tinta: '#1E293B',
          grafite: '#475569',
          espiral: '#94A3B8',
          destaque: '#2563EB',
        },
      },
      fontFamily: {
        sans: ['Inter', 'system-ui', 'sans-serif'],
        manuscrita: ['Kalam', 'cursive'],
      },
    },
  },
  plugins: [],
};
