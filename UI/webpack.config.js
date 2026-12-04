const path = require("path");
const MOD = require("./mod.json");
const MiniCssExtractPlugin = require("mini-css-extract-plugin");
const { CSSPresencePlugin } = require("./tools/css-presence");
const webpack = require("webpack");

const OUTPUT_DIR = path.resolve(__dirname, "dist");

// The game reads this block comment to identify the UI module.
// BannerPlugin adds the surrounding comment markers and the leading " * " for every line.
const banner = [
  "Cities: Skylines II UI Module",
  "",
  `Id: ${MOD.id}`,
  `Author: ${MOD.author}`,
  `Version: ${MOD.version}`,
  `Dependencies: ${MOD.dependencies.join(",")}`,
].join("\n");

module.exports = {
  mode: "production",
  stats: "normal",
  entry: {
    [MOD.id]: "./src/index.tsx",
  },
  externalsType: "window",
  externals: {
    react: "React",
    "react-dom": "ReactDOM",
    "cs2/modding": "cs2/modding",
    "cs2/api": "cs2/api",
    "cs2/bindings": "cs2/bindings",
    "cs2/l10n": "cs2/l10n",
    "cs2/ui": "cs2/ui",
    "cs2/input": "cs2/input",
    "cs2/utils": "cs2/utils",
    "cohtml/cohtml": "cohtml/cohtml",
  },
  module: {
    rules: [
      {
        test: /\.tsx?$/,
        use: "ts-loader",
        exclude: /node_modules/,
      },
      {
        test: /\.s?css$/,
        include: path.join(__dirname, "src"),
        use: [
          MiniCssExtractPlugin.loader,
          {
            loader: "css-loader",
            options: {
              url: true,
              importLoaders: 1,
              modules: {
                auto: true,
                exportLocalsConvention: "camelCase",
                localIdentName: "[local]_[hash:base64:3]",
              },
            },
          },
          "sass-loader",
        ],
      },
      {
        test: /\.(png|jpe?g|gif|svg)$/i,
        type: "asset/resource",
        generator: {
          filename: "images/[name][ext][query]",
        },
      },
    ],
  },
  resolve: {
    extensions: [".tsx", ".ts", ".js"],
    modules: ["node_modules", path.join(__dirname, "src")],
    alias: {
      "mod.json": path.resolve(__dirname, "mod.json"),
    },
  },
  output: {
    path: OUTPUT_DIR,
    filename: "[name].mjs",
    library: {
      type: "module",
    },
    publicPath: "coui://ui-mods/",
  },
  optimization: {
    minimize: false,
  },
  experiments: {
    outputModule: true,
  },
  plugins: [
    new MiniCssExtractPlugin(),
    new CSSPresencePlugin(),
    new webpack.BannerPlugin({ banner, raw: false, entryOnly: true }),
  ],
};
