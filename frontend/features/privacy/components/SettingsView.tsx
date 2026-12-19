import { DeleteSection } from "./DeleteSection";
import { DownloadSection } from "./DownloadSection";

/** The parent Settings page: download your data, then delete your family. */
export function SettingsView() {
    return (
        <div className="flex max-w-[720px] flex-col gap-6">
            <h1 className="font-heading text-4xl leading-tight">Settings</h1>
            <DownloadSection />
            <DeleteSection />
        </div>
    );
}
