import Link from "next/link";
import { TopNav } from "@/components/TopNav";

export default function ChildLayout({
    children,
}: Readonly<{ children: React.ReactNode }>) {
    return (
        <>
            <TopNav>
                <Link
                    href="/parent"
                    className="inline-flex min-h-11 items-center px-2 text-[15px] font-semibold"
                >
                    Parent area
                </Link>
            </TopNav>
            <main className="mx-auto flex max-w-[560px] flex-col items-center gap-7 px-6 pt-12 pb-16">
                {children}
            </main>
        </>
    );
}
