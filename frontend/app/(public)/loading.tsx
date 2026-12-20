import { LoadingRegion } from "@/components/LoadingRegion";
import { FormCardSkeleton } from "@/features/families/components/FormCardSkeleton";

/** Sign in and sign up check for an existing sign-in first; show the form's shape meanwhile. */
export default function Loading() {
    return (
        <LoadingRegion label="Loading" className="flex justify-center pt-6">
            <FormCardSkeleton fields={2} />
        </LoadingRegion>
    );
}
