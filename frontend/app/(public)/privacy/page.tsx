import type { Metadata } from "next";
import { PrivacyNoticeView } from "@/features/privacy/components/PrivacyNoticeView";

export const metadata: Metadata = { title: "Privacy notice" };

export default function PrivacyPage() {
    return <PrivacyNoticeView />;
}
