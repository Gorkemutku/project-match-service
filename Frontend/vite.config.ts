import react from "@vitejs/plugin-react";
import { defineConfig } from "vite";

export default defineConfig({
    plugins: [react()],
    server: {
        // FoodQr.Service CORS izni yalnızca http://localhost:5173 için açık.
        // strictPort: port doluysa sessizce 5174'e geçmek yerine hata ver.
        port: 5173,
        strictPort: true,
    },
});
