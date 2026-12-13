# Riven Framework - Unity Edition

## About
This is the project template for Neverway Unity projects using the Riven Framework. The template contains the [Riven Framework Package](https://github.com/Neverway/RivenFramework-UnityPackage) already included as a submodule along with our standardized folder structure and some starting assets, packages, and some hotfix scripts (That I likely need to embed into the framework later.) Updating the framework package can be done while it's embedded into a project and the changes pushed back to the remote, but it is recommended to do so from the package's official repo.

## How to create a Fragment Repository
Fragment Repositories are just project repos that are built off of this template and framework.
To create a Fragment Repo follow these steps:
1. Select `Use this template` on GitHub and create your new project repository
2. Clone your repository along with the framework package with `git clone --recurse-submodules <YOUR REPO URL>`
3. Open the `RivenFramework-Unity` folder in Unity and you're ready to rock 'n roll!

If you cloned your project but forgot to include the submodule for the framework package or the framework package folder is empty, you can run `git submodule update --init --recursive` in the repo's folder to fix it!

## How to update a Fragment Repository to a newer framework version
Make sure all of your changes in your fragment repository are committed and pushed then proceed!

**METHOD A: Update Script** <sup>(Recommended)</sup>
1. Go to `cd RivenFramework-Unity/Packages/com.neverway.riven/Tools~`
2. Run the `riven-framework-sync.sh`
3. Select option 2
4. Go to your git GUI of choice and push the framework version change in your project repository

**METHOD B: Manual Update**
1. Open a terminal in the package repo at `cd RivenFramework-Unity/Packages/com.neverway.riven`
2. `git fetch origin`
3. `git checkout main`
4. `git pull --rebase origin main`
5. Go to your git GUI of choice and push the framework version change in your project repository

Note that this does not automatically update any of the content in the Assets folder. Any content added to the framework's resources can be found in `RivenFramework-Unity/Packages/com.neverway.riven/Templates~` and `RivenFramework-Unity/Packages/com.neverway.riven/Resources` Any changes or additions made there would need to be migrated into your fragment repository by hand and is done this way to avoid breaking existing assets!

## How to make changes to the framework
The folder 'RivenFramework-Unity/Packages/com.neverway.riven' is its own git repository.
Please keep game-specific code out of the framework package!

**METHOD A: Update Script** <sup>(Recommended)</sup>
1. Go to `cd RivenFramework-Unity/Packages/com.neverway.riven/Tools~`
2. Run the `riven-framework-sync.sh`
3. Select option 1, type a commit message, and you're done!

**METHOD B: Manual Update**
1. Make your changes to the files in the framework package folder and open a terminal in the package repo at `cd RivenFramework-Unity/Packages/com.neverway.riven`
2. Run `git add -A` followed by `git commit -m "YOUR COMMIT MESSAGE HERE"`
3. Then find the name of your current branch with `git branch --show-current`
4. Run `git pull --rebase origin <CURRENT BRANCH>` with "<CURRENT BRANCH>" replaced with the branch name from the last step (skip this step if the branch doesn't exist on origin yet) (If this step fails and the branch DOES exist on the origin, fix the conflicts then run `git add -A` then `git rebase --continue` and continue to the next step)
5. Finally `git push -u origin <CURRENT BRANCH>` Once again replacing "<CURRENT BRANCH>"

AND DON'T FORGET TO COMMIT AND PUSH YOUR CHANGES TO THE SUBMODULE POINTER IN THE PROJECT REPOSITORY! Otherwise when people clone your project they'll be working with the outdated framework!

