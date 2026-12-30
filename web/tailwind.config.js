/** @type {import('tailwindcss').Config} */
export default {
  content: ['./index.html', './src/**/*.{ts,tsx}'],
  theme: {
    extend: {
      colors: {
        notebook: {
          paper: '#FDF8EC',
          rule: '#C8DCF0',
          margin: '#E57373',
          ink: '#1E293B',
          graphite: '#475569',
          spiral: '#94A3B8',
          accent: '#2563EB',
        },
      },
      fontFamily: {
        sans: ['Inter', 'system-ui', 'sans-serif'],
        handwritten: ['Kalam', 'cursive'],
      },
    },
  },
  plugins: [],
};
