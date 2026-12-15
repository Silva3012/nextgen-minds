import { getMyPortfolio } from "@/features/portfolio/projects/api/getMyPortfolio";
import { MyProjects } from "@/features/portfolio/projects/components/MyProjects";
import { PortfolioUnavailable } from "@/features/portfolio/projects/components/PortfolioUnavailable";

export const dynamic = "force-dynamic";

export default async function PortfolioPage() {
    const view = await getMyPortfolio();
    return view ? <MyProjects view={view} /> : <PortfolioUnavailable />;
}
