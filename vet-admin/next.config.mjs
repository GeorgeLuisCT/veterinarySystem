const API_PROXY_URL = (process.env.API_PROXY_URL || 'http://localhost:8085').replace(/\/$/, '')

/** @type {import('next').NextConfig} */
const nextConfig = {
  output: 'standalone',
  poweredByHeader: false,
  async rewrites() {
    return {
      fallback: [
        {
          source: '/api/:path*',
          destination: `${API_PROXY_URL}/api/:path*`,
        },
      ],
    }
  },
}

export default nextConfig
