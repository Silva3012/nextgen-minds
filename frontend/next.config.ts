import type { NextConfig } from "next";

const apiBaseUrl = process.env.API_BASE_URL ?? "http://localhost:5100";

const nextConfig: NextConfig = {
    output: "standalone",
    async rewrites() {
        return [{ source: "/api/:path*", destination: `${apiBaseUrl}/:path*` }];
    },
};

export default nextConfig;
