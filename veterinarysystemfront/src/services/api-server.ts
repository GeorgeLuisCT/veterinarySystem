import { cookies } from "next/headers";

export async function getUserInfo(tenant?: string) {
  const cookieStore = cookies(); 
  const token = (await cookieStore).get("token")?.value; 

  if (!token) {
    throw new Error("Unauthorized: No token found");
  }

  // En el servidor hace falta una URL absoluta: INTERNAL_API_URL (red interna de Docker) o, si no, la pública.
  const baseUrl = process.env.INTERNAL_API_URL || process.env.NEXT_PUBLIC_API_URL;
  const res = await fetch(`${baseUrl}/user/info`, {
    method: "GET",
    headers: {
      "Content-Type": "application/json",
      Authorization: `Bearer ${token}`,
      ...(tenant ? { "X-Tenant": tenant } : {}),
    },
    cache: "no-store", // Evita que Next.js use datos en caché
  });

  if (!res.ok) {
    throw new Error(`Failed to fetch user info: ${res.status}`);
  }

  return res.json();
}
