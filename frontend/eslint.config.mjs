import { defineConfig, globalIgnores } from "eslint/config";
import nextVitals from "eslint-config-next/core-web-vitals";
import tseslint from "typescript-eslint";
import prettier from "eslint-config-prettier/flat";

export default defineConfig([
    ...nextVitals,
    ...tseslint.configs.strict,
    prettier,
    globalIgnores([
        ".next/**",
        "node_modules/**",
        "lib/api/**",
        "next-env.d.ts",
        "coverage/**",
        "playwright-report/**",
        "test-results/**",
    ]),
]);
