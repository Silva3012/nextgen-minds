import Link from "next/link";
import { TopNav } from "@/components/TopNav";

export default function PublicLayout({
    children,
}: Readonly<{ children: React.ReactNode }>) {
    return (
        <>
            <TopNav>
                <Link href="/signin" className="text-[15px] font-semibold">
                    Sign in
                </Link>
            </TopNav>
            <main className="mx-auto max-w-[1200px] px-6 pt-10 pb-16">
                {children}
            </main>
        </>
    );
}
