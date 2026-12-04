import { serve } from "bun";
import index from "./index.html";

const isProduction = process.env.NODE_ENV === "production";

const server = serve({
  hostname: isProduction ? "0.0.0.0" : "localhost",
  port: 3000,

  routes: {
    "/robots.txt": new Response("User-agent: *\nAllow: /\n", {
      headers: { "Content-Type": "text/plain" },
    }),
    "/*": index,
  },

  development: !isProduction && {
    hmr: true,
    console: true,
  },


});


console.log(`🚀 Server running at ${server.url}`);