import type { Metadata } from "next";
import { Inter, Space_Grotesk } from "next/font/google";
import "./globals.css";

const spaceGrotesk = Space_Grotesk({
    subsets: ["latin"],
    weight: ["500", "700"],
    variable: "--font-space-grotesk",
});

const inter = Inter({
    subsets: ["latin"],
    weight: ["400", "500", "600", "700"],
    variable: "--font-inter",
});

export const metadata: Metadata = {
    title: "NextGen Minds",
    description: "Build real projects. Learn by making.",
};

export default function RootLayout({
    children,
}: Readonly<{ children: React.ReactNode }>) {
    return (
        <html
            lang="en"
            className={`${spaceGrotesk.variable} ${inter.variable}`}
        >
            <body className="min-h-screen">
                <header className="border-b border-border">
                    <div className="mx-auto flex max-w-[1200px] flex-wrap items-center gap-x-8 gap-y-3 px-6 py-3.5">
                        <span className="font-heading text-xl font-bold text-foreground">
                            NextGen Minds
                        </span>
                    </div>
                </header>
                <main className="mx-auto flex max-w-[1200px] flex-col gap-8 px-6 pt-10 pb-16">
                    {children}
                </main>
            </body>
        </html>
    );
}
